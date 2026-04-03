using System.Drawing;

namespace DesktopOrganizer.Core.Overlay;

public interface IOverlayHitZonePolicy
{
    OverlayInteractionResult Resolve(OverlayScene scene, Point point);
}
