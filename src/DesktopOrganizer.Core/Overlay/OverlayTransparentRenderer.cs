using System.Drawing;
using DesktopOrganizer.Shared.Shell;

namespace DesktopOrganizer.Core.Overlay;

public sealed class OverlayTransparentRenderer : IOverlayRenderer
{
    public void Render(Graphics graphics, OverlayRenderFrame frame)
    {
        if (!frame.ShowChildren)
        {
            return;
        }

        foreach (var child in frame.Children)
        {
            DrawIcon(graphics, child);
        }
    }

    private static void DrawIcon(Graphics graphics, OverlayRenderItem child)
    {
        if (string.IsNullOrWhiteSpace(child.IconPath))
        {
            return;
        }

        using var icon = ShellIconExtractor.ExtractLargeIcon(child.IconPath);
        if (icon is null)
        {
            return;
        }

        graphics.DrawIcon(icon, child.Bounds);
    }
}
