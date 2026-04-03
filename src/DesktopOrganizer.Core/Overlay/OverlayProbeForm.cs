using System.Drawing;
using System.Windows.Forms;

namespace DesktopOrganizer.Core.Overlay;

public sealed class OverlayProbeForm : Form, IOverlayWindow
{
    private const int WmNcHitTest = 0x0084;
    private const int HtClient = 1;
    private const int HtTransparent = -1;
    private OverlayScene _scene = new(Rectangle.Empty, Array.Empty<Rectangle>(), Size.Empty, Point.Empty);
    private readonly IOverlayRenderer _renderer;
    private readonly IOverlayHitZonePolicy _hitZonePolicy;

    private readonly System.Windows.Forms.Timer _closeTimer;

    public event Action<int>? ChildInvoked;

    public new event EventHandler? Closed;

    public OverlayProbeForm(Point anchorCenter, OverlayDirection direction = OverlayDirection.Right)
        : this(anchorCenter, OverlaySceneFactory.Create(new Rectangle(0, 0, 64, 64), 3, 24, 16, direction), new OverlayGuideRenderer(), new OverlayHitZonePolicy())
    {
    }

    public OverlayProbeForm(Point anchorCenter, OverlayScene scene, IOverlayRenderer renderer, IOverlayHitZonePolicy hitZonePolicy)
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

        ApplyScene(anchorCenter, scene);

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
        _closeTimer.Start();
    }

    public void SavePreview(string outputPath)
    {
        using var bitmap = new Bitmap(Width, Height);
        DrawToBitmap(bitmap, new Rectangle(0, 0, Width, Height));
        bitmap.Save(outputPath, System.Drawing.Imaging.ImageFormat.Png);
    }

    public void UpdateScene(Point anchorCenter, OverlayScene scene)
    {
        ApplyScene(anchorCenter, scene);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        _renderer.Render(e.Graphics, _scene);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);

        var interaction = _hitZonePolicy.Resolve(_scene, e.Location);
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
            if (_hitZonePolicy.Resolve(_scene, clientPoint).Zone != OverlayInteractionZone.Transparent)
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
            _closeTimer.Dispose();
        }

        base.Dispose(disposing);
    }

    private void ApplyScene(Point anchorCenter, OverlayScene scene)
    {
        _scene = scene;
        Width = _scene.CanvasSize.Width;
        Height = _scene.CanvasSize.Height;
        Location = new Point(anchorCenter.X - _scene.AnchorBounds.Left, anchorCenter.Y - _scene.AnchorBounds.Top);
        Invalidate();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        base.OnFormClosed(e);
        Closed?.Invoke(this, EventArgs.Empty);
    }
}
