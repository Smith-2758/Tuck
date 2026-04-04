using DesktopOrganizer.Core.Overlay;
using System.Drawing;

namespace DesktopOrganizer.Core.Tests.Overlay;

public sealed class OverlayProbeFormTests
{
    [Fact]
    public void Constructor_uses_non_magenta_transparency_configuration()
    {
        using var form = new OverlayProbeForm(
            new Point(320, 240),
            OverlayDirection.Right,
            [new OverlayDisplayItem("Word", null)]);

        Assert.NotEqual(Color.Magenta, form.BackColor);
        Assert.NotEqual(Color.Magenta, form.TransparencyKey);
    }
}
