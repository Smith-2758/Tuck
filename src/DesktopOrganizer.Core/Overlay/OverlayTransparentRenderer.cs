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
            DrawLabel(graphics, child);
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

    private static void DrawLabel(Graphics graphics, OverlayRenderItem child)
    {
        if (string.IsNullOrWhiteSpace(child.Label))
        {
            return;
        }

        var visibleBounds = child.VisibleBounds ?? child.Bounds;
        var labelHeight = visibleBounds.Height - child.Bounds.Height - 4;
        if (labelHeight <= 0)
        {
            return;
        }

        var labelBounds = new Rectangle(visibleBounds.Left, child.Bounds.Bottom + 4, visibleBounds.Width, labelHeight);
        using var brush = new SolidBrush(Color.WhiteSmoke);
        using var font = SystemFonts.MessageBoxFont ?? SystemFonts.DefaultFont;
        using var format = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
        };

        graphics.DrawString(child.Label, font, brush, labelBounds, format);
    }
}
