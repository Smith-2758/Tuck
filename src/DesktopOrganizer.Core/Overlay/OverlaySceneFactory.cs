using System.Drawing;

namespace DesktopOrganizer.Core.Overlay;

public static class OverlaySceneFactory
{
    public static OverlayScene Create(Rectangle anchorBounds, int childCount, int spacing, int padding, OverlayDirection direction)
    {
        var childBounds = OverlayLayoutCalculator.Calculate(anchorBounds, childCount, spacing, direction);
        return OverlaySceneLayout.Normalize(anchorBounds, childBounds, padding);
    }
}
