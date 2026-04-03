using System.Drawing;

namespace DesktopOrganizer.Core.Overlay;

public static class OverlayHitTester
{
    public static int? ResolveChildIndex(IReadOnlyList<Rectangle> childBounds, Point point)
    {
        for (var index = 0; index < childBounds.Count; index++)
        {
            if (childBounds[index].Contains(point))
            {
                return index;
            }
        }

        return null;
    }
}
