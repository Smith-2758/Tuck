using System.Drawing;
using System.Windows.Forms;

namespace DesktopOrganizer.Core.Overlay;

public sealed class OverlayProbeForm : Form, IOverlayWindow
{
    private const int WmNcHitTest = 0x0084;
    private const int HtClient = 1;
    private const int HtTransparent = -1;
    private static readonly TimeSpan AnimationDuration = TimeSpan.FromMilliseconds(180);
    private OverlayScene _scene = new(Rectangle.Empty, Array.Empty<Rectangle>(), Size.Empty, Point.Empty);
    private OverlayRenderFrame _frame = new(Rectangle.Empty, Array.Empty<OverlayRenderItem>(), Size.Empty, 0f, false, false);
    private readonly IOverlayRenderer _renderer;
    private readonly IOverlayHitZonePolicy _hitZonePolicy;

    private readonly System.Windows.Forms.Timer _closeTimer;
    private readonly System.Windows.Forms.Timer _animationTimer;
    private IReadOnlyList<OverlayDisplayItem> _displayItems = Array.Empty<OverlayDisplayItem>();
    private DateTimeOffset _lastAnimationTick;
    private float _animationProgress;
    private bool _isCollapsing;

    public event Action<int>? ChildInvoked;

    public new event EventHandler? Closed;

    public OverlayProbeForm(Point anchorCenter, OverlayDirection direction = OverlayDirection.Right)
        : this(
            anchorCenter,
            OverlaySceneFactory.Create(new Rectangle(0, 0, 64, 64), 3, 24, 16, direction),
            [new OverlayDisplayItem("Probe 1", null), new OverlayDisplayItem("Probe 2", null), new OverlayDisplayItem("Probe 3", null)],
            new OverlayGuideRenderer(),
            new OverlayHitZonePolicy())
    {
    }

    public OverlayProbeForm(Point anchorCenter, OverlayDirection direction, IReadOnlyList<OverlayDisplayItem> items)
        : this(anchorCenter, OverlaySceneFactory.Create(new Rectangle(0, 0, 64, 64), Math.Max(items.Count, 1), 24, 16, direction), items, new OverlayGuideRenderer(), new OverlayHitZonePolicy())
    {
    }

    public OverlayProbeForm(Point anchorCenter, OverlayScene scene, IReadOnlyList<OverlayDisplayItem> items, IOverlayRenderer renderer, IOverlayHitZonePolicy hitZonePolicy)
    {
        _renderer = renderer;
        _hitZonePolicy = hitZonePolicy;
        BackColor = Color.Magenta;
        TransparencyKey = Color.Magenta;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
        DoubleBuffered = true;
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);

        _animationTimer = new System.Windows.Forms.Timer { Interval = 16 };
        _animationTimer.Tick += (_, _) => AdvanceAnimation();

        SetItems(items);
        ApplyScene(anchorCenter, scene, resetAnimation: true);

        _closeTimer = new System.Windows.Forms.Timer { Interval = 1500 };
        _closeTimer.Tick += (_, _) => Close();
    }

    protected override CreateParams CreateParams
    {
        get
        {
            const int WsExLayered = 0x80000;
            const int WsExToolWindow = 0x80;

            var createParams = base.CreateParams;
            createParams.ExStyle |= WsExLayered | WsExToolWindow;
            return createParams;
        }
    }

    protected override bool ShowWithoutActivation => true;

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        _lastAnimationTick = DateTimeOffset.UtcNow;
        _animationTimer.Start();
        _closeTimer.Start();
    }

    public void SetItems(IReadOnlyList<OverlayDisplayItem> items)
    {
        _displayItems = items;
        RebuildFrame(isExpanded: _animationProgress > 0f, progress: _animationProgress);
    }

    public void SavePreview(string outputPath)
    {
        using var bitmap = new Bitmap(Width, Height);
        DrawToBitmap(bitmap, new Rectangle(0, 0, Width, Height));
        bitmap.Save(outputPath, System.Drawing.Imaging.ImageFormat.Png);
    }

    public void UpdateScene(Point anchorCenter, OverlayScene scene)
    {
        _isCollapsing = false;
        _closeTimer.Stop();
        _closeTimer.Start();
        _animationTimer.Start();
        ApplyScene(anchorCenter, scene, resetAnimation: false);
    }

    public void BeginCollapse()
    {
        if (IsDisposed || _isCollapsing)
        {
            return;
        }

        _isCollapsing = true;
        _lastAnimationTick = DateTimeOffset.UtcNow;
        _closeTimer.Stop();

        if (_animationProgress <= 0f)
        {
            Close();
            return;
        }

        _animationTimer.Start();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        _renderer.Render(e.Graphics, _frame);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);

        var interaction = _hitZonePolicy.Resolve(_frame, e.Location);
        if (interaction.Zone == OverlayInteractionZone.Child && interaction.ChildIndex is int resolvedIndex)
        {
            ChildInvoked?.Invoke(resolvedIndex);
        }
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WmNcHitTest)
        {
            var clientPoint = PointToClient(new Point((short)(m.LParam.ToInt32() & 0xFFFF), (short)((m.LParam.ToInt32() >> 16) & 0xFFFF)));
            if (_hitZonePolicy.Resolve(_frame, clientPoint).Zone != OverlayInteractionZone.Transparent)
            {
                m.Result = (IntPtr)HtClient;
                return;
            }

            m.Result = (IntPtr)HtTransparent;
            return;
        }

        base.WndProc(ref m);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _animationTimer.Dispose();
            _closeTimer.Dispose();
        }

        base.Dispose(disposing);
    }

    private void ApplyScene(Point anchorCenter, OverlayScene scene, bool resetAnimation)
    {
        _scene = scene;

        if (resetAnimation)
        {
            _animationProgress = 0f;
            _lastAnimationTick = DateTimeOffset.UtcNow;
            _isCollapsing = false;
        }

        RebuildFrame(isExpanded: !_isCollapsing, progress: _animationProgress);
        Width = _frame.CanvasSize.Width;
        Height = _frame.CanvasSize.Height;
        Location = new Point(anchorCenter.X - _frame.AnchorBounds.Left, anchorCenter.Y - _frame.AnchorBounds.Top);
        Invalidate();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _animationTimer.Stop();
        base.OnFormClosed(e);
        Closed?.Invoke(this, EventArgs.Empty);
    }

    private void AdvanceAnimation()
    {
        var now = DateTimeOffset.UtcNow;
        var elapsed = now - _lastAnimationTick;
        var delta = AnimationDuration <= TimeSpan.Zero
            ? 1f
            : (float)(elapsed.TotalMilliseconds / AnimationDuration.TotalMilliseconds);

        _animationProgress = Math.Clamp(_animationProgress + (_isCollapsing ? -delta : delta), 0f, 1f);
        _lastAnimationTick = now;
        RebuildFrame(isExpanded: !_isCollapsing, progress: _animationProgress);
        Invalidate();

        if (_isCollapsing && _animationProgress <= 0f)
        {
            _animationTimer.Stop();
            Close();
            return;
        }

        if (!_isCollapsing && _animationProgress >= 1f)
        {
            _animationTimer.Stop();
        }
    }

    private void RebuildFrame(bool isExpanded, float progress)
    {
        _frame = OverlayAnimatedLayout.Build(_scene, _displayItems, progress, isExpanded);
    }
}
