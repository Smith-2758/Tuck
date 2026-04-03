using System.Drawing;

namespace DesktopOrganizer.Core.Overlay;

public interface IOverlayHitZonePolicy
{
    OverlayInteractionResult Resolve(OverlayRenderFrame frame, Point point);
}
