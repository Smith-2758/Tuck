using DesktopOrganizer.Core.Bootstrap;
using DesktopOrganizer.Core.Groups;
using DesktopOrganizer.Core.Overlay;
using DesktopOrganizer.Shared.Configuration;

namespace DesktopOrganizer.Core.Tests.Bootstrap;

public sealed class RuntimeReloadPlannerTests
{
    [Fact]
    public void CreatePlan_requests_watcher_restart_when_desktop_folder_changes()
    {
        var currentState = CreateState("grp-office", @"C:\Users\Test\Desktop", ExpandDirection.Right, [CreateItem("Word", 0)]);
        var nextState = CreateState("grp-office", @"D:\Portable\Desktop", ExpandDirection.Right, [CreateItem("Word", 0)]);

        var plan = RuntimeReloadPlanner.CreatePlan(currentState, nextState, overlayIsVisible: false);

        Assert.True(plan.ApplyNewState);
        Assert.Equal(RuntimeWatcherAction.RestartDesktopWatcher, plan.WatcherAction);
        Assert.Equal(RuntimeOverlayAction.None, plan.OverlayAction);
    }

    [Fact]
    public void CreatePlan_requests_overlay_refresh_when_overlay_is_visible_and_runtime_changes()
    {
        var currentState = CreateState("grp-office", @"C:\Users\Test\Desktop", ExpandDirection.Right, [CreateItem("Word", 0), CreateItem("PowerPoint", 1)]);
        var nextState = CreateState("grp-office", @"C:\Users\Test\Desktop", ExpandDirection.Left, [CreateItem("Excel", 0), CreateItem("Teams", 1), CreateItem("Chrome", 2)]);

        var plan = RuntimeReloadPlanner.CreatePlan(currentState, nextState, overlayIsVisible: true);

        Assert.True(plan.ApplyNewState);
        Assert.Equal(RuntimeWatcherAction.None, plan.WatcherAction);
        Assert.Equal(RuntimeOverlayAction.RefreshVisibleOverlay, plan.OverlayAction);
        Assert.Equal(OverlayDirection.Left, plan.OverlayDirection);
        Assert.Equal(2, plan.OverlayItems.Count);
        Assert.Equal("Teams", plan.OverlayItems[0].Label);
        Assert.Equal("Chrome", plan.OverlayItems[1].Label);
    }

    [Fact]
    public void CreatePlan_hides_overlay_when_reload_removes_enabled_runtime()
    {
        var currentState = CreateState("grp-office", @"C:\Users\Test\Desktop", ExpandDirection.Right, [CreateItem("Word", 0)]);

        var plan = RuntimeReloadPlanner.CreatePlan(currentState, nextState: null, overlayIsVisible: true);

        Assert.False(plan.ApplyNewState);
        Assert.Equal(RuntimeWatcherAction.StopDesktopWatcher, plan.WatcherAction);
        Assert.Equal(RuntimeOverlayAction.HideOverlay, plan.OverlayAction);
    }

    [Fact]
    public void CreatePlan_keeps_overlay_idle_when_runtime_is_unchanged_and_hidden()
    {
        var currentState = CreateState("grp-office", @"C:\Users\Test\Desktop", ExpandDirection.Right, [CreateItem("Word", 0)]);
        var nextState = CreateState("grp-office", @"C:\Users\Test\Desktop", ExpandDirection.Right, [CreateItem("Word", 0)]);

        var plan = RuntimeReloadPlanner.CreatePlan(currentState, nextState, overlayIsVisible: false);

        Assert.True(plan.ApplyNewState);
        Assert.Equal(RuntimeWatcherAction.None, plan.WatcherAction);
        Assert.Equal(RuntimeOverlayAction.None, plan.OverlayAction);
    }

    [Fact]
    public void CreatePlan_refreshes_visible_overlay_when_label_visibility_setting_changes()
    {
        var currentState = CreateState("grp-office", @"C:\Users\Test\Desktop", ExpandDirection.Right, [CreateItem("Word", 0), CreateItem("Excel", 1)], showExpandedAppNames: false);
        var nextState = CreateState("grp-office", @"C:\Users\Test\Desktop", ExpandDirection.Right, [CreateItem("Word", 0), CreateItem("Excel", 1)], showExpandedAppNames: true);

        var plan = RuntimeReloadPlanner.CreatePlan(currentState, nextState, overlayIsVisible: true);

        Assert.Equal(RuntimeOverlayAction.RefreshVisibleOverlay, plan.OverlayAction);
        Assert.Single(plan.OverlayItems);
        Assert.Equal("Excel", plan.OverlayItems[0].Label);
    }

    private static LoadedConfiguredState CreateState(string groupId, string desktopFolder, ExpandDirection direction, IReadOnlyList<ItemConfig> items, bool showExpandedAppNames = true)
    {
        var config = new AppConfig(
            "1.0.0",
            "1.0.0",
            new GlobalSettings(true, true, 180, 24, LogLevel.Info, CollapseMode.AutoOnLeaveOrBlankClick, ExpandDirection.Right, showExpandedAppNames),
            [
                new GroupConfig(
                    groupId,
                    "Office",
                    true,
                    direction,
                    CollapseMode.AutoOnLeaveOrBlankClick,
                    new AnchorPolicy(AnchorSource.FirstItem, true, true),
                    new DesktopBinding(desktopFolder, Path.Combine(desktopFolder, "Anchor.lnk"), "Anchor.lnk", items[0].TargetPath),
                    items,
                    new RuntimeState(GroupHealthStatus.Healthy, null, null, null, null, null, false, null))
            ]);

        var runtime = new ConfiguredGroupRuntime(new GroupSession(groupId, CollapseMode.AutoOnLeaveOrBlankClick, direction), items, desktopFolder);
        return new LoadedConfiguredState(Path.Combine(desktopFolder, "desktop-organizer.json"), config, [runtime], runtime);
    }

    private static ItemConfig CreateItem(string name, int order)
    {
        return new ItemConfig($"item-{name.ToLowerInvariant()}", name, ItemType.Shortcut, $@"C:\Users\Test\Desktop\{name}.lnk", $@"C:\Apps\{name}.exe", string.Empty, $@"C:\Apps\{name}", IconSource.Shortcut, true, order);
    }
}
