using System.Drawing;

namespace DesktopOrganizer.Core.Overlay;

public interface IOverlayRenderer
{
    void Render(Graphics graphics, OverlayRenderFrame frame);
}
