using System.Drawing;
using System.Windows.Forms;

namespace DesktopOrganizer.Core.Overlay;

public sealed class OverlayGuideRenderer : IOverlayRenderer
{
    public void Render(Graphics graphics, OverlayRenderFrame frame)
    {
        using var anchorPen = new Pen(Color.White, 3);
        using var guidePen = new Pen(Color.FromArgb(180, 255, 255, 255), 1);

        graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        graphics.DrawRectangle(anchorPen, frame.AnchorBounds);

        if (!frame.ShowChildren)
        {
            return;
        }

        foreach (var child in frame.Children)
        {
            graphics.DrawLine(guidePen, frame.AnchorBounds.Right, frame.AnchorBounds.Top + (frame.AnchorBounds.Height / 2), child.Bounds.Left, child.Bounds.Top + (child.Bounds.Height / 2));
            DrawIcon(graphics, child);
            DrawLabel(graphics, child);
        }
    }

    private static void DrawIcon(Graphics graphics, OverlayRenderItem child)
    {
        var iconBounds = new Rectangle(child.Bounds.Left, child.Bounds.Top, child.Bounds.Width, child.Bounds.Height);
        using var icon = TryLoadIcon(child.IconPath);

        if (icon is null)
        {
            using var fallbackPen = new Pen(Color.White, 2);
            graphics.DrawRectangle(fallbackPen, iconBounds);
            return;
        }

        graphics.DrawIcon(icon, iconBounds);
    }

    private static void DrawLabel(Graphics graphics, OverlayRenderItem child)
    {
        var labelBounds = new Rectangle(child.Bounds.Left - 24, child.Bounds.Bottom + 6, child.Bounds.Width + 48, 28);
        var shadowBounds = new Rectangle(labelBounds.Left + 2, labelBounds.Top + 2, labelBounds.Width, labelBounds.Height);
        var font = SystemFonts.MessageBoxFont ?? SystemFonts.DefaultFont;
        const TextFormatFlags flags = TextFormatFlags.HorizontalCenter
            | TextFormatFlags.Top
            | TextFormatFlags.EndEllipsis
            | TextFormatFlags.NoPrefix
            | TextFormatFlags.NoPadding;

        TextRenderer.DrawText(graphics, child.Label, font, shadowBounds, Color.Black, Color.Transparent, flags);
        TextRenderer.DrawText(graphics, child.Label, font, labelBounds, Color.White, Color.Transparent, flags);
    }

    private static Icon? TryLoadIcon(string? iconPath)
    {
        if (string.IsNullOrWhiteSpace(iconPath))
        {
            return null;
        }

        var expandedPath = Environment.ExpandEnvironmentVariables(iconPath);
        if (!File.Exists(expandedPath))
        {
            return null;
        }

        return Icon.ExtractAssociatedIcon(expandedPath);
    }
}
