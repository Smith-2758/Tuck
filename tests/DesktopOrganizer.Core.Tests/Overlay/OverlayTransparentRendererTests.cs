using DesktopOrganizer.Core.Overlay;
using System.Drawing;

namespace DesktopOrganizer.Core.Tests.Overlay;

public sealed class OverlayTransparentRendererTests
{
    [Fact]
    public void Render_leaves_canvas_unchanged_when_frame_is_collapsed()
    {
        var renderer = new OverlayTransparentRenderer();
        var frame = new OverlayRenderFrame(
            new Rectangle(16, 16, 64, 64),
            [new OverlayRenderItem(new Rectangle(104, 16, 64, 64), "Word", null)],
            new Size(200, 120),
            0f,
            false,
            false);

        using var bitmap = new Bitmap(frame.CanvasSize.Width, frame.CanvasSize.Height);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.Clear(Color.Lime);

        renderer.Render(graphics, frame);

        Assert.Equal(Color.Lime.ToArgb(), bitmap.GetPixel(32, 32).ToArgb());
        Assert.Equal(Color.Lime.ToArgb(), bitmap.GetPixel(120, 40).ToArgb());
    }

    [Fact]
    public void Render_draws_child_icons_without_drawing_anchor_guides()
    {
        var renderer = new OverlayTransparentRenderer();
        var systemFile = Path.Combine(Environment.SystemDirectory, "notepad.exe");
        Assert.True(File.Exists(systemFile), $"Expected system file at '{systemFile}'.");

        var frame = new OverlayRenderFrame(
            new Rectangle(16, 16, 64, 64),
            [new OverlayRenderItem(new Rectangle(104, 16, 64, 64), "Word", systemFile)],
            new Size(240, 140),
            1f,
            true,
            true);

        using var bitmap = new Bitmap(frame.CanvasSize.Width, frame.CanvasSize.Height);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.Clear(Color.Lime);

        renderer.Render(graphics, frame);

        var childPixelsChanged = false;
        for (var y = 16; y < 80; y++)
        {
            for (var x = 104; x < 168; x++)
            {
                if (bitmap.GetPixel(x, y).ToArgb() != Color.Lime.ToArgb())
                {
                    childPixelsChanged = true;
                    break;
                }
            }

            if (childPixelsChanged)
            {
                break;
            }
        }

        Assert.True(childPixelsChanged);
        Assert.Equal(Color.Lime.ToArgb(), bitmap.GetPixel(32, 32).ToArgb());
        Assert.Equal(Color.Lime.ToArgb(), bitmap.GetPixel(80, 48).ToArgb());
    }

    [Fact]
    public void Render_draws_label_text_when_item_label_is_present()
    {
        var renderer = new OverlayTransparentRenderer();
        var frame = new OverlayRenderFrame(
            new Rectangle(16, 16, 64, 64),
            [new OverlayRenderItem(new Rectangle(104, 16, 64, 64), "Word", null, new Rectangle(96, 16, 80, 92))],
            new Size(240, 140),
            1f,
            true,
            true);

        using var bitmap = new Bitmap(frame.CanvasSize.Width, frame.CanvasSize.Height);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.Clear(Color.Lime);

        renderer.Render(graphics, frame);

        var labelPixelsChanged = false;
        for (var y = 80; y < 108; y++)
        {
            for (var x = 96; x < 176; x++)
            {
                if (bitmap.GetPixel(x, y).ToArgb() != Color.Lime.ToArgb())
                {
                    labelPixelsChanged = true;
                    break;
                }
            }

            if (labelPixelsChanged)
            {
                break;
            }
        }

        Assert.True(labelPixelsChanged);
    }
}
