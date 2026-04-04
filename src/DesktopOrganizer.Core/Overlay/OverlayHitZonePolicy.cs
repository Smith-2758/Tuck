using System.Drawing;

namespace DesktopOrganizer.Core.Overlay;

public sealed class OverlayHitZonePolicy : IOverlayHitZonePolicy
{
    public OverlayInteractionResult Resolve(OverlayRenderFrame frame, Point point)
    {
        if (!frame.AllowChildInteraction)
        {
            return new OverlayInteractionResult(OverlayInteractionZone.Transparent);
        }

        if (!frame.ShowChildren)
        {
            return new OverlayInteractionResult(OverlayInteractionZone.Transparent);
        }

        var childIndex = OverlayHitTester.ResolveChildIndex(frame.Children.Select(child => child.HitBounds).ToArray(), point);
        if (childIndex is int resolvedIndex)
        {
            return new OverlayInteractionResult(OverlayInteractionZone.Child, resolvedIndex);
        }

        return new OverlayInteractionResult(OverlayInteractionZone.Transparent);
    }

    public bool ContainsVisiblePoint(OverlayRenderFrame frame, Point point)
    {
        if (!frame.ShowChildren)
        {
            return false;
        }

        return frame.Children.Any(child => child.HitBounds.Contains(point));
    }
}
