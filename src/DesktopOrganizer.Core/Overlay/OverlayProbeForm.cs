using System.Drawing;
using System.Windows.Forms;

namespace DesktopOrganizer.Core.Overlay;

public sealed class OverlayProbeForm : Form
{
    private const int WmNcHitTest = 0x0084;
    private const int HtClient = 1;
    private const int HtTransparent = -1;
    private readonly OverlayScene _scene;

    private readonly System.Windows.Forms.Timer _closeTimer;

    public event Action<int>? ChildInvoked;

    public OverlayProbeForm(Point anchorCenter, OverlayDirection direction = OverlayDirection.Right)
    {
        BackColor = Color.Magenta;
        TransparencyKey = Color.Magenta;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
        DoubleBuffered = true;

        var anchorBounds = new Rectangle(0, 0, 64, 64);
        var childBounds = OverlayLayoutCalculator.Calculate(anchorBounds, 3, 24, direction);
        _scene = OverlaySceneLayout.Normalize(anchorBounds, childBounds, 16);

        Width = _scene.CanvasSize.Width;
        Height = _scene.CanvasSize.Height;
        Location = new Point(anchorCenter.X - _scene.AnchorBounds.Left, anchorCenter.Y - _scene.AnchorBounds.Top);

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

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        using var anchorPen = new Pen(Color.White, 3);
        using var childPen = new Pen(Color.DeepSkyBlue, 2);
        using var guidePen = new Pen(Color.FromArgb(180, 255, 255, 255), 1);

        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        e.Graphics.DrawRectangle(anchorPen, _scene.AnchorBounds);

        foreach (var child in _scene.ChildBounds)
        {
            e.Graphics.DrawLine(guidePen, _scene.AnchorBounds.Right, _scene.AnchorBounds.Top + (_scene.AnchorBounds.Height / 2), child.Left, child.Top + (child.Height / 2));
            e.Graphics.DrawRectangle(childPen, child);
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);

        var childIndex = OverlayHitTester.ResolveChildIndex(_scene.ChildBounds, e.Location);
        if (childIndex is int resolvedIndex)
        {
            ChildInvoked?.Invoke(resolvedIndex);
        }
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WmNcHitTest)
        {
            var clientPoint = PointToClient(new Point((short)(m.LParam.ToInt32() & 0xFFFF), (short)((m.LParam.ToInt32() >> 16) & 0xFFFF)));
            if (_scene.AnchorBounds.Contains(clientPoint) || OverlayHitTester.ResolveChildIndex(_scene.ChildBounds, clientPoint) is not null)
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
}
