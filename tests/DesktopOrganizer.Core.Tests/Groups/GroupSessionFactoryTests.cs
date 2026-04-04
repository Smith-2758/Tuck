using DesktopOrganizer.Core.Groups;
using DesktopOrganizer.Shared.Configuration;

namespace DesktopOrganizer.Core.Tests.Groups;

public sealed class GroupSessionFactoryTests
{
    [Fact]
    public void CreateEnabled_returns_runtime_for_each_enabled_group_with_enabled_items()
    {
        var config = new AppConfig(
            "1.0.0",
            "1.0.0",
            new GlobalSettings(true, true, 180, 72, LogLevel.Info, CollapseMode.AutoOnLeaveOrBlankClick, ExpandDirection.Right),
            [
                new GroupConfig(
                    "grp-office",
                    "Office",
                    true,
                    ExpandDirection.Right,
                    CollapseMode.AutoOnLeaveOrBlankClick,
                    new AnchorPolicy(AnchorSource.FirstItem, true, true),
                    new DesktopBinding(@"C:\Users\Test\Desktop", @"C:\Users\Test\Desktop\Word.lnk", "Word.lnk", "word.exe"),
                    [new ItemConfig("item-word", "Word", ItemType.Shortcut, null, "word.exe", string.Empty, null, IconSource.Shortcut, true, 0)],
                    new RuntimeState(GroupHealthStatus.Healthy, null, null, null, null, null, false, null)),
                new GroupConfig(
                    "grp-creative",
                    "Creative",
                    true,
                    ExpandDirection.Left,
                    CollapseMode.ManualByWheel,
                    new AnchorPolicy(AnchorSource.FirstItem, true, true),
                    new DesktopBinding(@"C:\Users\Test\Desktop", @"C:\Users\Test\Desktop\Figma.lnk", "Figma.lnk", "figma.exe"),
                    [new ItemConfig("item-figma", "Figma", ItemType.Shortcut, null, "figma.exe", string.Empty, null, IconSource.Shortcut, true, 0)],
                    new RuntimeState(GroupHealthStatus.Healthy, null, null, null, null, null, false, null))
            ]);

        var runtimes = GroupSessionFactory.CreateEnabled(config);

        Assert.Equal(2, runtimes.Count);
        Assert.Equal("grp-office", runtimes[0].Session.GroupId);
        Assert.Equal("grp-creative", runtimes[1].Session.GroupId);
    }

    [Fact]
    public void CreateFirstEnabled_returns_runtime_for_first_enabled_group()
    {
        var config = new AppConfig(
            "1.0.0",
            "1.0.0",
            new GlobalSettings(true, true, 180, 72, LogLevel.Info, CollapseMode.AutoOnLeaveOrBlankClick, ExpandDirection.Right),
            [
                new GroupConfig(
                    "grp-disabled",
                    "Disabled",
                    false,
                    ExpandDirection.Left,
                    CollapseMode.ManualByWheel,
                    new AnchorPolicy(AnchorSource.FirstItem, true, true),
                    new DesktopBinding(@"C:\Users\Test\Desktop", null, null, null),
                    [new ItemConfig("a", "A", ItemType.Shortcut, null, "a.exe", string.Empty, null, IconSource.Shortcut, true, 0)],
                    new RuntimeState(GroupHealthStatus.Healthy, null, null, null, null, null, false, null)),
                new GroupConfig(
                    "grp-office",
                    "Office",
                    true,
                    ExpandDirection.Right,
                    CollapseMode.AutoOnLeaveOrBlankClick,
                    new AnchorPolicy(AnchorSource.FirstItem, true, true),
                    new DesktopBinding(@"C:\Users\Test\Desktop", @"C:\Users\Test\Desktop\Word.lnk", "Word.lnk", "word.exe"),
                    [
                        new ItemConfig("item-word", "Word", ItemType.Shortcut, null, "word.exe", string.Empty, null, IconSource.Shortcut, true, 0),
                        new ItemConfig("item-excel", "Excel", ItemType.Shortcut, null, "excel.exe", string.Empty, null, IconSource.Shortcut, true, 1),
                    ],
                    new RuntimeState(GroupHealthStatus.Healthy, null, null, null, null, null, false, null)),
            ]);

        var runtime = GroupSessionFactory.CreateFirstEnabled(config);

        Assert.NotNull(runtime);
        Assert.Equal("grp-office", runtime!.Session.GroupId);
        Assert.Equal(2, runtime.LaunchTargets.Count);
        Assert.Equal("word.exe", runtime.LaunchTargets[0].TargetPath);
    }

    [Fact]
    public void CreateFirstEnabled_returns_null_when_no_group_is_enabled()
    {
        var config = new AppConfig(
            "1.0.0",
            "1.0.0",
            new GlobalSettings(true, true, 180, 72, LogLevel.Info, CollapseMode.AutoOnLeaveOrBlankClick, ExpandDirection.Right),
            []);

        var runtime = GroupSessionFactory.CreateFirstEnabled(config);

        Assert.Null(runtime);
    }

    [Fact]
    public void CreateFirstEnabled_skips_enabled_groups_without_enabled_items()
    {
        var config = new AppConfig(
            "1.0.0",
            "1.0.0",
            new GlobalSettings(true, true, 180, 72, LogLevel.Info, CollapseMode.AutoOnLeaveOrBlankClick, ExpandDirection.Right),
            [
                new GroupConfig(
                    "grp-empty",
                    "Empty",
                    true,
                    ExpandDirection.Left,
                    CollapseMode.ManualByWheel,
                    new AnchorPolicy(AnchorSource.FirstItem, true, true),
                    new DesktopBinding(@"C:\Users\Test\Desktop", null, null, null),
                    [new ItemConfig("disabled", "Disabled", ItemType.Shortcut, null, "disabled.exe", string.Empty, null, IconSource.Shortcut, false, 0)],
                    new RuntimeState(GroupHealthStatus.Healthy, null, null, null, null, null, false, null)),
                new GroupConfig(
                    "grp-office",
                    "Office",
                    true,
                    ExpandDirection.Right,
                    CollapseMode.AutoOnLeaveOrBlankClick,
                    new AnchorPolicy(AnchorSource.FirstItem, true, true),
                    new DesktopBinding(@"C:\Users\Test\Desktop", @"C:\Users\Test\Desktop\Word.lnk", "Word.lnk", "word.exe"),
                    [new ItemConfig("item-word", "Word", ItemType.Shortcut, null, "word.exe", string.Empty, null, IconSource.Shortcut, true, 0)],
                    new RuntimeState(GroupHealthStatus.Healthy, null, null, null, null, null, false, null)),
            ]);

        var runtime = GroupSessionFactory.CreateFirstEnabled(config);

        Assert.NotNull(runtime);
        Assert.Equal("grp-office", runtime!.Session.GroupId);
        Assert.Single(runtime.LaunchTargets);
    }
}
