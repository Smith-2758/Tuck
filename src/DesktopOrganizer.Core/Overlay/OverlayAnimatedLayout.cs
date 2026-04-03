using System.Drawing;

namespace DesktopOrganizer.Core.Overlay;

public static class OverlayAnimatedLayout
{
    public static OverlayRenderFrame Build(OverlayScene scene, IReadOnlyList<OverlayDisplayItem> items, float progress, bool isExpanded)
    {
        var clampedProgress = Math.Clamp(progress, 0f, 1f);
        var easedProgress = OverlayAnimationProgress.EaseOutCubic(clampedProgress);
        var showChildren = clampedProgress > 0f;
        var childCount = Math.Min(scene.ChildBounds.Count, items.Count);
        var children = new List<OverlayRenderItem>(childCount);

        for (var index = 0; index < childCount; index++)
        {
            var finalBounds = scene.ChildBounds[index];
            var bounds = showChildren
                ? Lerp(scene.AnchorBounds, finalBounds, easedProgress)
                : scene.AnchorBounds;

            children.Add(new OverlayRenderItem(bounds, items[index].Label, items[index].IconPath));
        }

        return new OverlayRenderFrame(
            scene.AnchorBounds,
            children,
            scene.CanvasSize,
            clampedProgress,
            showChildren,
            isExpanded && clampedProgress > 0f);
    }

    private static Rectangle Lerp(Rectangle start, Rectangle end, float progress)
    {
        return new Rectangle(
            Lerp(start.Left, end.Left, progress),
            Lerp(start.Top, end.Top, progress),
            Lerp(start.Width, end.Width, progress),
            Lerp(start.Height, end.Height, progress));
    }

    private static int Lerp(int start, int end, float progress)
    {
        return start + (int)Math.Round((end - start) * progress);
    }
}
