using System.Drawing;

namespace DesktopOrganizer.Core.Overlay;

public sealed class OverlayGuideRenderer : IOverlayRenderer
{
    public void Render(Graphics graphics, OverlayScene scene)
    {
        using var anchorPen = new Pen(Color.White, 3);
        using var childPen = new Pen(Color.DeepSkyBlue, 2);
        using var guidePen = new Pen(Color.FromArgb(180, 255, 255, 255), 1);

        graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        graphics.DrawRectangle(anchorPen, scene.AnchorBounds);

        foreach (var child in scene.ChildBounds)
        {
            graphics.DrawLine(guidePen, scene.AnchorBounds.Right, scene.AnchorBounds.Top + (scene.AnchorBounds.Height / 2), child.Left, child.Top + (child.Height / 2));
            graphics.DrawRectangle(childPen, child);
        }
    }
}
