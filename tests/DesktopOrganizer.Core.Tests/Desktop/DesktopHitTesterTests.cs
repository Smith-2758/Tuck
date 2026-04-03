using DesktopOrganizer.Core.Desktop;

namespace DesktopOrganizer.Core.Tests.Desktop;

public sealed class DesktopHitTesterTests
{
    [Fact]
    public void HitTest_returns_null_when_point_is_outside_all_icon_bounds()
    {
        var icons = new[]
        {
            new DesktopIconSnapshot("Word", @"C:\Users\Test\Desktop\Word.lnk", 10, 10, 64, 64),
            new DesktopIconSnapshot("Excel", @"C:\Users\Test\Desktop\Excel.lnk", 100, 10, 64, 64),
        };

        var hit = DesktopHitTester.HitTest(icons, 500, 500);

        Assert.Null(hit);
    }

    [Fact]
    public void HitTest_returns_icon_when_point_is_inside_bounds()
    {
        var icons = new[]
        {
            new DesktopIconSnapshot("Word", @"C:\Users\Test\Desktop\Word.lnk", 10, 10, 64, 64),
            new DesktopIconSnapshot("Excel", @"C:\Users\Test\Desktop\Excel.lnk", 100, 10, 64, 64),
        };

        var hit = DesktopHitTester.HitTest(icons, 120, 20);

        Assert.NotNull(hit);
        Assert.Equal("Excel", hit!.DisplayName);
    }
}
