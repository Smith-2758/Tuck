using DesktopOrganizer.Core.Overlay;
using System.Drawing;

namespace DesktopOrganizer.Core.Tests.Overlay;

public sealed class OverlayGuideRendererTests
{
    [Fact]
    public void Render_skips_child_drawing_when_frame_is_collapsed()
    {
        var renderer = new OverlayGuideRenderer();
        var frame = new OverlayRenderFrame(
            new Rectangle(16, 16, 64, 64),
            [new OverlayRenderItem(new Rectangle(104, 16, 64, 64), "Word", null)],
            new Size(200, 120),
            0f,
            false,
            false);

        using var bitmap = new Bitmap(frame.CanvasSize.Width, frame.CanvasSize.Height);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.Clear(Color.Magenta);

        renderer.Render(graphics, frame);

        Assert.Equal(Color.Magenta.ToArgb(), bitmap.GetPixel(120, 40).ToArgb());
    }

    [Fact]
    public void Render_draws_white_text_with_dark_shadow_and_no_background_fill()
    {
        var renderer = new OverlayGuideRenderer();
        var frame = new OverlayRenderFrame(
            new Rectangle(16, 16, 64, 64),
            [new OverlayRenderItem(new Rectangle(104, 16, 64, 64), "Word", null)],
            new Size(240, 140),
            1f,
            true,
            true);

        using var bitmap = new Bitmap(frame.CanvasSize.Width, frame.CanvasSize.Height);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.Clear(Color.Magenta);

        renderer.Render(graphics, frame);

        var hasWhitePixel = false;
        var hasDarkPixel = false;

        for (var y = 70; y < 120; y++)
        {
            for (var x = 90; x < 210; x++)
            {
                var pixel = bitmap.GetPixel(x, y);
                hasWhitePixel |= pixel.R > 220 && pixel.G > 220 && pixel.B > 220;
                hasDarkPixel |= pixel.R < 120 && pixel.G < 20 && pixel.B < 120;
            }
        }

        Assert.True(hasWhitePixel);
        Assert.True(hasDarkPixel);
        Assert.Equal(Color.Magenta.ToArgb(), bitmap.GetPixel(82, 118).ToArgb());
    }

    [Fact]
    public void Render_avoids_magenta_fringe_in_label_band()
    {
        var renderer = new OverlayGuideRenderer();
        var frame = new OverlayRenderFrame(
            new Rectangle(16, 16, 64, 64),
            [new OverlayRenderItem(new Rectangle(104, 16, 64, 64), "Word", null)],
            new Size(240, 140),
            1f,
            true,
            true);

        using var bitmap = new Bitmap(frame.CanvasSize.Width, frame.CanvasSize.Height);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.Clear(Color.Magenta);

        renderer.Render(graphics, frame);

        var hasFringePixel = false;

        for (var y = 82; y < 116; y++)
        {
            for (var x = 80; x < 200; x++)
            {
                var pixel = bitmap.GetPixel(x, y);
                hasFringePixel |= pixel.ToArgb() != Color.Magenta.ToArgb()
                    && pixel.R > 150
                    && pixel.B > 150
                    && pixel.G < 100;
            }
        }

        Assert.False(hasFringePixel);
    }
}
