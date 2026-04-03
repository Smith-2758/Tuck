using System.Drawing;
using System.Windows.Forms;

namespace DesktopOrganizer.Core.Overlay;

public sealed class OverlayProbeForm : Form
{
    private const int WmNcHitTest = 0x0084;
    private const int HtClient = 1;
    private const int HtTransparent = -1;

    private readonly Rectangle _anchorBounds;
    private readonly IReadOnlyList<Rectangle> _childBounds;
    private readonly System.Windows.Forms.Timer _closeTimer;

    public event Action<int>? ChildInvoked;

    public OverlayProbeForm(Point anchorCenter)
    {
        BackColor = Color.Magenta;
        TransparencyKey = Color.Magenta;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
        DoubleBuffered = true;
        Width = 360;
        Height = 140;
        Location = new Point(Math.Max(0, anchorCenter.X - 40), Math.Max(0, anchorCenter.Y - 40));

        _anchorBounds = new Rectangle(0, 0, 64, 64);
        _childBounds =
        [
            new Rectangle(88, 0, 64, 64),
            new Rectangle(176, 0, 64, 64),
            new Rectangle(264, 0, 64, 64),
        ];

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
        e.Graphics.DrawRectangle(anchorPen, _anchorBounds);

        foreach (var child in _childBounds)
        {
            e.Graphics.DrawLine(guidePen, _anchorBounds.Right, _anchorBounds.Top + (_anchorBounds.Height / 2), child.Left, child.Top + (child.Height / 2));
            e.Graphics.DrawRectangle(childPen, child);
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);

        var childIndex = OverlayHitTester.ResolveChildIndex(_childBounds, e.Location);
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
            if (_anchorBounds.Contains(clientPoint) || OverlayHitTester.ResolveChildIndex(_childBounds, clientPoint) is not null)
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
