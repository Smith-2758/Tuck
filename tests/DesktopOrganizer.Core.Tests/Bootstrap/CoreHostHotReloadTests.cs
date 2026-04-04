using DesktopOrganizer.Core.Bootstrap;
using DesktopOrganizer.Core.Desktop;
using DesktopOrganizer.Core.Groups;
using DesktopOrganizer.Core.Overlay;
using DesktopOrganizer.Core.Watchers;
using DesktopOrganizer.Shared.Configuration;
using System.Drawing;
using System.Reflection;

namespace DesktopOrganizer.Core.Tests.Bootstrap;

public sealed class CoreHostHotReloadTests : IDisposable
{
    private readonly string _tempDirectory;
    private readonly string _configPath;

    public CoreHostHotReloadTests()
    {
        _tempDirectory = Path.Combine(Path.GetTempPath(), "desktop-organizer-core-reload-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDirectory);
        _configPath = Path.Combine(_tempDirectory, "desktop-organizer.json");
    }

    [Fact]
    public async Task HandleQueuedConfigReload_updates_visible_overlay_with_new_runtime()
    {
        var initialConfig = CreateConfig(ExpandDirection.Right, _tempDirectory, [
            CreateItem("Word", "Word.lnk", @"C:\Apps\Word.exe", 0),
            CreateItem("PowerPoint", "PowerPoint.lnk", @"C:\Apps\PowerPoint.exe", 1)
        ]);
        var updatedConfig = CreateConfig(ExpandDirection.Left, _tempDirectory, [
            CreateItem("Excel", "Excel.lnk", @"C:\Apps\Excel.exe", 0),
            CreateItem("Teams", "Teams.lnk", @"C:\Apps\Teams.exe", 1),
            CreateItem("Chrome", "Chrome.lnk", @"C:\Apps\Chrome.exe", 2)
        ]);
        await new ConfigStore(_configPath).SaveAsync(updatedConfig, CancellationToken.None);

        using var host = new CoreHost(new CoreRuntimeOptions(CoreRuntimeMode.M0Demo), TextWriter.Null);
        var fakeOverlay = new FakeOverlayController();
        SetField(host, "_activeConfigPath", _configPath);
        SetField(host, "_activeConfig", initialConfig);
        SetField(host, "_configuredRuntimes", GroupSessionFactory.CreateEnabled(initialConfig));
        SetField(host, "_configuredRuntime", GroupSessionFactory.CreateFirstEnabled(initialConfig));
        SetField(host, "_overlayController", fakeOverlay);
        SetField(host, "_lastOverlayAnchorPoint", new Point(320, 240));
        SetField(host, "_lastOverlayAnchorBounds", new Rectangle(0, 0, 72, 80));
        SetField(host, "_configReloadPending", true);
        SetField(host, "_lastConfigReloadSignalAt", DateTimeOffset.UtcNow - TimeSpan.FromSeconds(1));

        InvokeNonPublic(host, "HandleQueuedConfigReload");

        Assert.Equal(1, fakeOverlay.UpdateCallCount);
        Assert.Equal(new Point(320, 240), fakeOverlay.LastAnchorCenter);
        Assert.Equal(OverlayDirection.Left, fakeOverlay.LastDirection);
        Assert.Equal(2, fakeOverlay.LastItems.Count);
        Assert.Equal("Teams", fakeOverlay.LastItems[0].Label);
        Assert.Equal("Chrome", fakeOverlay.LastItems[1].Label);

        var runtime = GetField<ConfiguredGroupRuntime?>(host, "_configuredRuntime");
        Assert.NotNull(runtime);
        Assert.Equal(Shared.Configuration.ExpandDirection.Left, runtime!.Session.ExpandDirection);
    }

    [Fact]
    public async Task HandleQueuedConfigReload_keeps_existing_state_when_new_config_is_invalid()
    {
        var initialConfig = CreateConfig(ExpandDirection.Right, _tempDirectory, [CreateItem("Word", "Word.lnk", @"C:\Apps\Word.exe", 0)]);
        await new ConfigStore(_configPath).SaveAsync(initialConfig, CancellationToken.None);
        await File.WriteAllTextAsync(_configPath, "{ invalid json", CancellationToken.None);

        using var host = new CoreHost(new CoreRuntimeOptions(CoreRuntimeMode.M0Demo), TextWriter.Null);
        var currentRuntime = GroupSessionFactory.CreateFirstEnabled(initialConfig);
        SetField(host, "_activeConfigPath", _configPath);
        SetField(host, "_activeConfig", initialConfig);
        SetField(host, "_configuredRuntimes", GroupSessionFactory.CreateEnabled(initialConfig));
        SetField(host, "_configuredRuntime", currentRuntime);
        SetField(host, "_configReloadPending", true);
        SetField(host, "_lastConfigReloadSignalAt", DateTimeOffset.UtcNow - TimeSpan.FromSeconds(1));

        InvokeNonPublic(host, "HandleQueuedConfigReload");

        var activeConfig = GetField<AppConfig?>(host, "_activeConfig");
        var runtime = GetField<ConfiguredGroupRuntime?>(host, "_configuredRuntime");
        Assert.NotNull(activeConfig);
        Assert.Equal(initialConfig.Groups[0].Name, activeConfig!.Groups[0].Name);
        Assert.Equal(currentRuntime!.Session.ExpandDirection, runtime!.Session.ExpandDirection);
    }

    [Fact]
    public async Task HandleConfigFileChanged_queues_reload_that_next_tick_applies()
    {
        var initialConfig = CreateConfig(ExpandDirection.Right, _tempDirectory, [CreateItem("Word", "Word.lnk", @"C:\Apps\Word.exe", 0)]);
        var updatedConfig = CreateConfig(ExpandDirection.Left, _tempDirectory, [CreateItem("Excel", "Excel.lnk", @"C:\Apps\Excel.exe", 0)]);
        await new ConfigStore(_configPath).SaveAsync(updatedConfig, CancellationToken.None);

        using var host = new CoreHost(new CoreRuntimeOptions(CoreRuntimeMode.M0Demo), TextWriter.Null);
        SetField(host, "_activeConfigPath", _configPath);
        SetField(host, "_activeConfig", initialConfig);
        SetField(host, "_configuredRuntimes", GroupSessionFactory.CreateEnabled(initialConfig));
        SetField(host, "_configuredRuntime", GroupSessionFactory.CreateFirstEnabled(initialConfig));

        InvokeNonPublic(host, "HandleConfigFileChanged", null, new ConfigFileChangedEvent(_configPath, DateTimeOffset.UtcNow - TimeSpan.FromSeconds(1)));
        InvokeNonPublic(host, "HandleQueuedConfigReload");

        var runtime = GetField<ConfiguredGroupRuntime?>(host, "_configuredRuntime");
        Assert.NotNull(runtime);
        Assert.Equal(Shared.Configuration.ExpandDirection.Left, runtime!.Session.ExpandDirection);
        Assert.Equal("Excel", runtime.LaunchTargets[0].Name);
    }

    [Fact]
    public void IsAnchorHit_returns_false_for_non_anchor_icon_and_true_for_anchor_icon()
    {
        using var host = new CoreHost(new CoreRuntimeOptions(CoreRuntimeMode.M0Demo), TextWriter.Null);
        var runtime = new ConfiguredGroupRuntime(
            new GroupSession("grp-office", CollapseMode.AutoOnLeaveOrBlankClick, ExpandDirection.Right),
            [
                CreateItem("Word", "Word.lnk", @"C:\Apps\Word.exe", 0),
                CreateItem("Excel", "Excel.lnk", @"C:\Apps\Excel.exe", 1)
            ],
            _tempDirectory);

        var anchorHit = new DesktopIconSnapshot("Word", "Word", 0, 0, 32, 32);
        var childHit = new DesktopIconSnapshot("Excel", "Excel", 0, 0, 32, 32);

        var anchorResult = (bool)InvokeNonPublic(host, "IsAnchorHit", runtime, anchorHit)!;
        var childResult = (bool)InvokeNonPublic(host, "IsAnchorHit", runtime, childHit)!;

        Assert.True(anchorResult);
        Assert.False(childResult);
    }

    [Fact]
    public void BuildOverlayDisplayItems_skips_anchor_and_keeps_remaining_order()
    {
        using var host = new CoreHost(new CoreRuntimeOptions(CoreRuntimeMode.M0Demo), TextWriter.Null);
        var runtime = new ConfiguredGroupRuntime(
            new GroupSession("grp-office", CollapseMode.AutoOnLeaveOrBlankClick, ExpandDirection.Right),
            [
                CreateItem("Word", "Word.lnk", @"C:\Apps\Word.exe", 0),
                CreateItem("Excel", "Excel.lnk", @"C:\Apps\Excel.exe", 1),
                CreateItem("Chrome", "Chrome.lnk", @"C:\Apps\Chrome.exe", 2)
            ],
            _tempDirectory);

        SetField(host, "_configuredRuntime", runtime);

        var overlayItems = (IReadOnlyList<OverlayDisplayItem>)InvokeNonPublic(host, "BuildOverlayDisplayItems")!;

        Assert.Equal(2, overlayItems.Count);
        Assert.Equal("Excel", overlayItems[0].Label);
        Assert.Equal("Chrome", overlayItems[1].Label);
    }

    [Fact]
    public void BuildOverlayDisplayItems_hides_labels_when_global_setting_is_disabled()
    {
        using var host = new CoreHost(new CoreRuntimeOptions(CoreRuntimeMode.M0Demo), TextWriter.Null);
        var config = CreateConfig(ExpandDirection.Right, _tempDirectory,
            [
                CreateItem("Word", "Word.lnk", @"C:\Apps\Word.exe", 0),
                CreateItem("Excel", "Excel.lnk", @"C:\Apps\Excel.exe", 1)
            ]);
        config = config with
        {
            GlobalSettings = config.GlobalSettings with { ShowExpandedAppNames = false }
        };
        var runtime = GroupSessionFactory.CreateFirstEnabled(config);
        Assert.NotNull(runtime);

        SetField(host, "_activeConfig", config);
        SetField(host, "_configuredRuntime", runtime);

        var overlayItems = (IReadOnlyList<OverlayDisplayItem>)InvokeNonPublic(host, "BuildOverlayDisplayItems")!;

        Assert.Single(overlayItems);
        Assert.Equal(string.Empty, overlayItems[0].Label);
    }

    [Fact]
    public void ShouldKeepAutoOverlayVisible_returns_true_when_cursor_is_over_anchor_hit()
    {
        using var host = new CoreHost(new CoreRuntimeOptions(CoreRuntimeMode.M0Demo), TextWriter.Null);
        var config = CreateConfig(ExpandDirection.Right, _tempDirectory,
            [
                CreateItem("Word", "Word.lnk", @"C:\Apps\Word.exe", 0),
                CreateItem("Excel", "Excel.lnk", @"C:\Apps\Excel.exe", 1)
            ]);
        var runtime = GroupSessionFactory.CreateFirstEnabled(config);
        Assert.NotNull(runtime);

        SetField(host, "_configuredRuntime", runtime);
        SetField(host, "_overlayController", new FakeOverlayController { IsVisibleResult = true, ContainsScreenPointResult = false });

        var keepVisible = (bool)InvokeNonPublic(host, "ShouldKeepAutoOverlayVisible", new Point(20, 20), new DesktopIconSnapshot("Word", "Word", 0, 0, 32, 32))!;

        Assert.True(keepVisible);
    }

    [Fact]
    public void ShouldKeepAutoOverlayVisible_returns_true_when_cursor_is_over_overlay_region()
    {
        using var host = new CoreHost(new CoreRuntimeOptions(CoreRuntimeMode.M0Demo), TextWriter.Null);
        var config = CreateConfig(ExpandDirection.Right, _tempDirectory,
            [
                CreateItem("Word", "Word.lnk", @"C:\Apps\Word.exe", 0),
                CreateItem("Excel", "Excel.lnk", @"C:\Apps\Excel.exe", 1)
            ]);
        var runtime = GroupSessionFactory.CreateFirstEnabled(config);
        Assert.NotNull(runtime);

        SetField(host, "_configuredRuntime", runtime);
        SetField(host, "_overlayController", new FakeOverlayController { IsVisibleResult = true, ContainsScreenPointResult = true });

        var keepVisible = (bool)InvokeNonPublic(host, "ShouldKeepAutoOverlayVisible", new Point(240, 40), null)!;

        Assert.True(keepVisible);
    }

    [Fact]
    public void ResolveLaunchTargetForChildIndex_skips_anchor_item()
    {
        using var host = new CoreHost(new CoreRuntimeOptions(CoreRuntimeMode.M0Demo), TextWriter.Null);
        var runtime = new ConfiguredGroupRuntime(
            new GroupSession("grp-office", CollapseMode.AutoOnLeaveOrBlankClick, ExpandDirection.Right),
            [
                CreateItem("Word", "Word.lnk", @"C:\Apps\Word.exe", 0),
                CreateItem("Excel", "Excel.lnk", @"C:\Apps\Excel.exe", 1),
                CreateItem("Chrome", "Chrome.lnk", @"C:\Apps\Chrome.exe", 2)
            ],
            _tempDirectory);

        var firstChild = (ItemConfig?)InvokeNonPublic(host, "ResolveLaunchTargetForChildIndex", runtime, 0);
        var secondChild = (ItemConfig?)InvokeNonPublic(host, "ResolveLaunchTargetForChildIndex", runtime, 1);

        Assert.NotNull(firstChild);
        Assert.NotNull(secondChild);
        Assert.Equal("Excel", firstChild!.Name);
        Assert.Equal("Chrome", secondChild!.Name);
    }

    [Fact]
    public void ResolveRuntimeForHit_returns_matching_group_even_when_group_is_not_first_enabled()
    {
        using var host = new CoreHost(new CoreRuntimeOptions(CoreRuntimeMode.M0Demo), TextWriter.Null);
        var config = new AppConfig(
            "1.0.0",
            "1.0.0",
            new GlobalSettings(true, true, 180, 24, LogLevel.Info, CollapseMode.AutoOnLeaveOrBlankClick, ExpandDirection.Right),
            [
                new GroupConfig(
                    "grp-office",
                    "Office",
                    true,
                    ExpandDirection.Right,
                    CollapseMode.AutoOnLeaveOrBlankClick,
                    new AnchorPolicy(AnchorSource.FirstItem, true, true),
                    new DesktopBinding(_tempDirectory, Path.Combine(_tempDirectory, "Word.lnk"), "Word.lnk", @"C:\Apps\Word.exe"),
                    [
                        CreateItem("Word", "Word.lnk", @"C:\Apps\Word.exe", 0),
                        CreateItem("Excel", "Excel.lnk", @"C:\Apps\Excel.exe", 1)
                    ],
                    new RuntimeState(GroupHealthStatus.Healthy, null, null, null, null, null, false, null)),
                new GroupConfig(
                    "grp-creative",
                    "Creative",
                    true,
                    ExpandDirection.Left,
                    CollapseMode.AutoOnLeaveOrBlankClick,
                    new AnchorPolicy(AnchorSource.FirstItem, true, true),
                    new DesktopBinding(_tempDirectory, Path.Combine(_tempDirectory, "Figma.lnk"), "Figma.lnk", @"C:\Apps\Figma.exe"),
                    [
                        CreateItem("Figma", "Figma.lnk", @"C:\Apps\Figma.exe", 0),
                        CreateItem("Photoshop", "Photoshop.lnk", @"C:\Apps\Photoshop.exe", 1)
                    ],
                    new RuntimeState(GroupHealthStatus.Healthy, null, null, null, null, null, false, null))
            ]);

        SetField(host, "_activeConfig", config);
        SetField(host, "_configuredRuntimes", GroupSessionFactory.CreateEnabled(config));

        var hit = new DesktopIconSnapshot("Figma", "Figma", 0, 0, 32, 32);
        var runtime = (ConfiguredGroupRuntime?)InvokeNonPublic(host, "ResolveRuntimeForHit", hit);

        Assert.NotNull(runtime);
        Assert.Equal("grp-creative", runtime!.Session.GroupId);
    }

    [Fact]
    public void BuildOverlayAnchorBounds_uses_desktop_icon_size()
    {
        using var host = new CoreHost(new CoreRuntimeOptions(CoreRuntimeMode.M0Demo), TextWriter.Null);
        var hit = new DesktopIconSnapshot("Word", "Word", 120, 240, 72, 80);

        var bounds = (Rectangle)InvokeNonPublic(host, "BuildOverlayAnchorBounds", hit)!;

        Assert.Equal(new Rectangle(0, 0, 72, 80), bounds);
    }

    [Fact]
    public void ResolveOverlayAnchorCenter_uses_hit_icon_center_instead_of_wheel_point()
    {
        using var host = new CoreHost(new CoreRuntimeOptions(CoreRuntimeMode.M0Demo), TextWriter.Null);
        var hit = new DesktopIconSnapshot("Word", "Word", 100, 200, 72, 80);

        var center = (Point)InvokeNonPublic(host, "ResolveOverlayAnchorCenter", hit)!;

        Assert.Equal(new Point(136, 240), center);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDirectory))
        {
            Directory.Delete(_tempDirectory, recursive: true);
        }
    }

    private static AppConfig CreateConfig(ExpandDirection direction, string desktopFolder, IReadOnlyList<ItemConfig> items)
    {
        var anchorItem = items.OrderBy(item => item.Order).First();
        return new AppConfig(
            "1.0.0",
            "1.0.0",
            new GlobalSettings(true, true, 180, 24, LogLevel.Info, CollapseMode.AutoOnLeaveOrBlankClick, ExpandDirection.Right, true),
            [
                new GroupConfig(
                    "grp-office",
                    "Office",
                    true,
                    direction,
                    CollapseMode.AutoOnLeaveOrBlankClick,
                    new AnchorPolicy(AnchorSource.FirstItem, true, true),
                    new DesktopBinding(desktopFolder, anchorItem.ShortcutPath, Path.GetFileName(anchorItem.ShortcutPath), anchorItem.TargetPath),
                    items,
                    new RuntimeState(GroupHealthStatus.Healthy, null, null, null, null, null, false, null))
            ]);
    }

    private static ItemConfig CreateItem(string name, string shortcutName, string targetPath, int order)
    {
        return new ItemConfig($"item-{name.ToLowerInvariant()}", name, ItemType.Shortcut, Path.Combine(@"C:\Users\Test\Desktop", shortcutName), targetPath, string.Empty, Path.GetDirectoryName(targetPath), IconSource.Shortcut, true, order);
    }

    private static void SetField(object target, string fieldName, object? value)
    {
        var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(field);
        field!.SetValue(target, value);
    }

    private static T GetField<T>(object target, string fieldName)
    {
        var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(field);
        return (T)field!.GetValue(target)!;
    }

    private static object? InvokeNonPublic(object target, string methodName, params object?[]? arguments)
    {
        var method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic);
        Assert.NotNull(method);
        return method!.Invoke(target, arguments);
    }

    private sealed class FakeOverlayController : IOverlayController
    {
        public event Action<int>? ChildInvoked
        {
            add { }
            remove { }
        }

        public event EventHandler? Closed
        {
            add { }
            remove { }
        }

        public bool IsVisibleResult { get; set; } = true;

        public bool ContainsScreenPointResult { get; set; }

        public bool IsVisible => IsVisibleResult;

        public int UpdateCallCount { get; private set; }

        public Point LastAnchorCenter { get; private set; }

        public Rectangle LastAnchorBounds { get; private set; }

        public OverlayDirection LastDirection { get; private set; }

        public IReadOnlyList<OverlayDisplayItem> LastItems { get; private set; } = Array.Empty<OverlayDisplayItem>();

        public void Show(Point anchorCenter, Rectangle anchorBounds, OverlayDirection direction, IReadOnlyList<OverlayDisplayItem> items)
        {
        }

        public void Update(Point anchorCenter, Rectangle anchorBounds, OverlayDirection direction, IReadOnlyList<OverlayDisplayItem> items)
        {
            UpdateCallCount++;
            LastAnchorCenter = anchorCenter;
            LastAnchorBounds = anchorBounds;
            LastDirection = direction;
            LastItems = items;
        }

        public void SavePreview(string outputPath)
        {
        }

        public bool ContainsScreenPoint(Point screenPoint)
        {
            return ContainsScreenPointResult;
        }

        public void Hide()
        {
        }

        public void Dispose()
        {
        }
    }
}
