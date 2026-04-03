using System.Drawing;

namespace DesktopOrganizer.Core.Overlay;

public sealed class OverlayHitZonePolicy : IOverlayHitZonePolicy
{
    public OverlayInteractionResult Resolve(OverlayScene scene, Point point)
    {
        if (scene.AnchorBounds.Contains(point))
        {
            return new OverlayInteractionResult(OverlayInteractionZone.Anchor);
        }

        var childIndex = OverlayHitTester.ResolveChildIndex(scene.ChildBounds, point);
        if (childIndex is int resolvedIndex)
        {
            return new OverlayInteractionResult(OverlayInteractionZone.Child, resolvedIndex);
        }

        return new OverlayInteractionResult(OverlayInteractionZone.Transparent);
    }
}
