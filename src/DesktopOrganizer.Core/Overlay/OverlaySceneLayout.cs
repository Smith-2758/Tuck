using System.Drawing;

namespace DesktopOrganizer.Core.Overlay;

public static class OverlaySceneLayout
{
    public static OverlayScene Normalize(Rectangle anchorBounds, IReadOnlyList<Rectangle> childBounds, int padding)
    {
        var minLeft = Math.Min(anchorBounds.Left, childBounds.Min(rect => rect.Left));
        var minTop = Math.Min(anchorBounds.Top, childBounds.Min(rect => rect.Top));
        var maxRight = Math.Max(anchorBounds.Right, childBounds.Max(rect => rect.Right));
        var maxBottom = Math.Max(anchorBounds.Bottom, childBounds.Max(rect => rect.Bottom));

        var offsetX = padding - minLeft;
        var offsetY = padding - minTop;

        var normalizedAnchor = Offset(anchorBounds, offsetX, offsetY);
        var normalizedChildren = childBounds.Select(rect => Offset(rect, offsetX, offsetY)).ToArray();
        var canvasWidth = (maxRight - minLeft) + (padding * 2);
        var canvasHeight = (maxBottom - minTop) + (padding * 2);

        return new OverlayScene(normalizedAnchor, normalizedChildren, new Size(canvasWidth, canvasHeight), new Point(offsetX, offsetY));
    }

    private static Rectangle Offset(Rectangle rect, int offsetX, int offsetY)
    {
        return new Rectangle(rect.Left + offsetX, rect.Top + offsetY, rect.Width, rect.Height);
    }
}

public sealed record OverlayScene(Rectangle AnchorBounds, IReadOnlyList<Rectangle> ChildBounds, Size CanvasSize, Point Offset);
