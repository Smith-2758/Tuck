using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace DesktopOrganizer.Core.Overlay;

public sealed class OverlayProbeForm : Form, IOverlayWindow
{
    private const int WmNcHitTest = 0x0084;
    private const int HtClient = 1;
    private const int HtTransparent = -1;
    private const int UlwAlpha = 0x2;
    private const byte AcSrcOver = 0x0;
    private const byte AcSrcAlpha = 0x1;
    private static readonly TimeSpan AnimationDuration = TimeSpan.FromMilliseconds(180);
    private OverlayScene _scene = new(Rectangle.Empty, Array.Empty<Rectangle>(), Size.Empty, Point.Empty);
    private OverlayRenderFrame _frame = new(Rectangle.Empty, Array.Empty<OverlayRenderItem>(), Size.Empty, 0f, false, false);
    private readonly IOverlayRenderer _renderer;
    private readonly IOverlayHitZonePolicy _hitZonePolicy;

    private readonly System.Windows.Forms.Timer _closeTimer;
    private readonly System.Windows.Forms.Timer _animationTimer;
    private IReadOnlyList<OverlayDisplayItem> _displayItems = Array.Empty<OverlayDisplayItem>();
    private Bitmap? _previewBitmap;
    private DateTimeOffset _lastAnimationTick;
    private float _animationProgress;
    private bool _isCollapsing;

    public event Action<int>? ChildInvoked;

    public new event EventHandler? Closed;

    public OverlayProbeForm(Point anchorCenter, OverlayDirection direction = OverlayDirection.Right)
        : this(anchorCenter, new Rectangle(0, 0, 64, 64), direction)
    {
    }

    public OverlayProbeForm(Point anchorCenter, Rectangle anchorBounds, OverlayDirection direction = OverlayDirection.Right)
        : this(
            anchorCenter,
            OverlaySceneFactory.Create(anchorBounds, 3, 24, 16, direction),
            [new OverlayDisplayItem("Probe 1", null), new OverlayDisplayItem("Probe 2", null), new OverlayDisplayItem("Probe 3", null)],
            new OverlayTransparentRenderer(),
            new OverlayHitZonePolicy())
    {
    }

    public OverlayProbeForm(Point anchorCenter, OverlayDirection direction, IReadOnlyList<OverlayDisplayItem> items)
        : this(anchorCenter, new Rectangle(0, 0, 64, 64), direction, items)
    {
    }

    public OverlayProbeForm(Point anchorCenter, Rectangle anchorBounds, OverlayDirection direction, IReadOnlyList<OverlayDisplayItem> items)
        : this(anchorCenter, OverlaySceneFactory.Create(anchorBounds, Math.Max(items.Count, 1), 24, 16, direction), items, new OverlayTransparentRenderer(), new OverlayHitZonePolicy())
    {
    }

    public OverlayProbeForm(Point anchorCenter, OverlayScene scene, IReadOnlyList<OverlayDisplayItem> items, IOverlayRenderer renderer, IOverlayHitZonePolicy hitZonePolicy)
    {
        _renderer = renderer;
        _hitZonePolicy = hitZonePolicy;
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
        ApplyLayeredSurface();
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
        if (_previewBitmap is null)
        {
            return;
        }

        _previewBitmap.Save(outputPath, ImageFormat.Png);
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
            _previewBitmap?.Dispose();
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
        ApplyLayeredSurface();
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
        ApplyLayeredSurface();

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

    private void ApplyLayeredSurface()
    {
        if (!IsHandleCreated || Width <= 0 || Height <= 0)
        {
            return;
        }

        using var bitmap = new Bitmap(Width, Height, PixelFormat.Format32bppArgb);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.Clear(Color.Transparent);
            _renderer.Render(graphics, _frame);
        }

        _previewBitmap?.Dispose();
        _previewBitmap = (Bitmap)bitmap.Clone();

        ApplyBitmap(bitmap);
    }

    private void ApplyBitmap(Bitmap bitmap)
    {
        var screenDc = GetDC(IntPtr.Zero);
        var memoryDc = CreateCompatibleDC(screenDc);
        var hBitmap = bitmap.GetHbitmap(Color.FromArgb(0));
        var oldBitmap = SelectObject(memoryDc, hBitmap);

        try
        {
            var size = new NativeSize(bitmap.Width, bitmap.Height);
            var sourcePoint = new NativePoint(0, 0);
            var topPos = new NativePoint(Left, Top);
            var blend = new BlendFunction(AcSrcOver, 0, 255, AcSrcAlpha);

            UpdateLayeredWindow(Handle, screenDc, ref topPos, ref size, memoryDc, ref sourcePoint, 0, ref blend, UlwAlpha);
        }
        finally
        {
            SelectObject(memoryDc, oldBitmap);
            DeleteObject(hBitmap);
            DeleteDC(memoryDc);
            ReleaseDC(IntPtr.Zero, screenDc);
        }
    }

    [System.Runtime.InteropServices.DllImport("user32.dll", SetLastError = true)]
    private static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref NativePoint pptDst, ref NativeSize psize, IntPtr hdcSrc, ref NativePoint pptSrc, int crKey, ref BlendFunction pblend, int dwFlags);

    [System.Runtime.InteropServices.DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr GetDC(IntPtr hWnd);

    [System.Runtime.InteropServices.DllImport("user32.dll", SetLastError = true)]
    private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDc);

    [System.Runtime.InteropServices.DllImport("gdi32.dll", SetLastError = true)]
    private static extern IntPtr CreateCompatibleDC(IntPtr hdc);

    [System.Runtime.InteropServices.DllImport("gdi32.dll", SetLastError = true)]
    private static extern bool DeleteDC(IntPtr hdc);

    [System.Runtime.InteropServices.DllImport("gdi32.dll", SetLastError = true)]
    private static extern IntPtr SelectObject(IntPtr hdc, IntPtr hObject);

    [System.Runtime.InteropServices.DllImport("gdi32.dll", SetLastError = true)]
    private static extern bool DeleteObject(IntPtr hObject);

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct NativePoint
    {
        public int X;
        public int Y;

        public NativePoint(int x, int y)
        {
            X = x;
            Y = y;
        }
    }

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct NativeSize
    {
        public int CX;
        public int CY;

        public NativeSize(int cx, int cy)
        {
            CX = cx;
            CY = cy;
        }
    }

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential, Pack = 1)]
    private struct BlendFunction
    {
        public byte BlendOp;
        public byte BlendFlags;
        public byte SourceConstantAlpha;
        public byte AlphaFormat;

        public BlendFunction(byte blendOp, byte blendFlags, byte sourceConstantAlpha, byte alphaFormat)
        {
            BlendOp = blendOp;
            BlendFlags = blendFlags;
            SourceConstantAlpha = sourceConstantAlpha;
            AlphaFormat = alphaFormat;
        }
    }
}
