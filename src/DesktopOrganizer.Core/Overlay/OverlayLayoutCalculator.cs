using System.Drawing;

namespace DesktopOrganizer.Core.Overlay;

public static class OverlayLayoutCalculator
{
    public static IReadOnlyList<Rectangle> Calculate(Rectangle anchorBounds, int childCount, int spacing, OverlayDirection direction)
    {
        var children = new List<Rectangle>(childCount);
        var step = anchorBounds.Width + spacing;

        for (var index = 0; index < childCount; index++)
        {
            var left = direction switch
            {
                OverlayDirection.Right => anchorBounds.Left + ((index + 1) * step),
                OverlayDirection.Left => anchorBounds.Left - ((index + 1) * step),
                OverlayDirection.Center => anchorBounds.Left + ((index - (childCount / 2)) * step),
                _ => anchorBounds.Left + ((index + 1) * step),
            };

            children.Add(new Rectangle(left, anchorBounds.Top, anchorBounds.Width, anchorBounds.Height));
        }

        return children;
    }
}
