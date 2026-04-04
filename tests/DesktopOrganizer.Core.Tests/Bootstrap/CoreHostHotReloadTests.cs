using DesktopOrganizer.Core.Bootstrap;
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
        var initialConfig = CreateConfig(ExpandDirection.Right, desktopFolder: _tempDirectory, itemName: "Word", shortcutName: "Word.lnk", targetPath: @"C:\Apps\Word.exe");
        var updatedConfig = CreateConfig(ExpandDirection.Left, desktopFolder: _tempDirectory, itemName: "Excel", shortcutName: "Excel.lnk", targetPath: @"C:\Apps\Excel.exe");
        await new ConfigStore(_configPath).SaveAsync(updatedConfig, CancellationToken.None);

        using var host = new CoreHost(new CoreRuntimeOptions(CoreRuntimeMode.M0Demo), TextWriter.Null);
        var fakeOverlay = new FakeOverlayController();
        SetField(host, "_activeConfigPath", _configPath);
        SetField(host, "_activeConfig", initialConfig);
        SetField(host, "_configuredRuntime", GroupSessionFactory.CreateFirstEnabled(initialConfig));
        SetField(host, "_overlayController", fakeOverlay);
        SetField(host, "_lastOverlayAnchorPoint", new Point(320, 240));
        SetField(host, "_configReloadPending", true);
        SetField(host, "_lastConfigReloadSignalAt", DateTimeOffset.UtcNow - TimeSpan.FromSeconds(1));

        InvokeNonPublic(host, "HandleQueuedConfigReload");

        Assert.Equal(1, fakeOverlay.UpdateCallCount);
        Assert.Equal(new Point(320, 240), fakeOverlay.LastAnchorCenter);
        Assert.Equal(OverlayDirection.Left, fakeOverlay.LastDirection);
        Assert.Equal("Excel", fakeOverlay.LastItems[0].Label);

        var runtime = GetField<ConfiguredGroupRuntime?>(host, "_configuredRuntime");
        Assert.NotNull(runtime);
        Assert.Equal(Shared.Configuration.ExpandDirection.Left, runtime!.Session.ExpandDirection);
    }

    [Fact]
    public async Task HandleQueuedConfigReload_keeps_existing_state_when_new_config_is_invalid()
    {
        var initialConfig = CreateConfig(ExpandDirection.Right, desktopFolder: _tempDirectory, itemName: "Word", shortcutName: "Word.lnk", targetPath: @"C:\Apps\Word.exe");
        await new ConfigStore(_configPath).SaveAsync(initialConfig, CancellationToken.None);
        await File.WriteAllTextAsync(_configPath, "{ invalid json", CancellationToken.None);

        using var host = new CoreHost(new CoreRuntimeOptions(CoreRuntimeMode.M0Demo), TextWriter.Null);
        var currentRuntime = GroupSessionFactory.CreateFirstEnabled(initialConfig);
        SetField(host, "_activeConfigPath", _configPath);
        SetField(host, "_activeConfig", initialConfig);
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
        var initialConfig = CreateConfig(ExpandDirection.Right, desktopFolder: _tempDirectory, itemName: "Word", shortcutName: "Word.lnk", targetPath: @"C:\Apps\Word.exe");
        var updatedConfig = CreateConfig(ExpandDirection.Left, desktopFolder: _tempDirectory, itemName: "Excel", shortcutName: "Excel.lnk", targetPath: @"C:\Apps\Excel.exe");
        await new ConfigStore(_configPath).SaveAsync(updatedConfig, CancellationToken.None);

        using var host = new CoreHost(new CoreRuntimeOptions(CoreRuntimeMode.M0Demo), TextWriter.Null);
        SetField(host, "_activeConfigPath", _configPath);
        SetField(host, "_activeConfig", initialConfig);
        SetField(host, "_configuredRuntime", GroupSessionFactory.CreateFirstEnabled(initialConfig));

        InvokeNonPublic(host, "HandleConfigFileChanged", null, new ConfigFileChangedEvent(_configPath, DateTimeOffset.UtcNow - TimeSpan.FromSeconds(1)));
        InvokeNonPublic(host, "HandleQueuedConfigReload");

        var runtime = GetField<ConfiguredGroupRuntime?>(host, "_configuredRuntime");
        Assert.NotNull(runtime);
        Assert.Equal(Shared.Configuration.ExpandDirection.Left, runtime!.Session.ExpandDirection);
        Assert.Equal("Excel", runtime.LaunchTargets[0].Name);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDirectory))
        {
            Directory.Delete(_tempDirectory, recursive: true);
        }
    }

    private static AppConfig CreateConfig(ExpandDirection direction, string desktopFolder, string itemName, string shortcutName, string targetPath)
    {
        return new AppConfig(
            "1.0.0",
            "1.0.0",
            new GlobalSettings(true, true, 180, 24, LogLevel.Info, CollapseMode.AutoOnLeaveOrBlankClick, ExpandDirection.Right),
            [
                new GroupConfig(
                    "grp-office",
                    "Office",
                    true,
                    direction,
                    CollapseMode.AutoOnLeaveOrBlankClick,
                    new AnchorPolicy(AnchorSource.FirstItem, true, true),
                    new DesktopBinding(desktopFolder, Path.Combine(desktopFolder, shortcutName), shortcutName, targetPath),
                    [new ItemConfig($"item-{itemName.ToLowerInvariant()}", itemName, ItemType.Shortcut, Path.Combine(desktopFolder, shortcutName), targetPath, string.Empty, Path.GetDirectoryName(targetPath), IconSource.Shortcut, true, 0)],
                    new RuntimeState(GroupHealthStatus.Healthy, null, null, null, null, null, false, null))
            ]);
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

    private static void InvokeNonPublic(object target, string methodName, params object?[]? arguments)
    {
        var method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(method);
        method!.Invoke(target, arguments);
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

        public bool IsVisible => true;

        public int UpdateCallCount { get; private set; }

        public Point LastAnchorCenter { get; private set; }

        public OverlayDirection LastDirection { get; private set; }

        public IReadOnlyList<OverlayDisplayItem> LastItems { get; private set; } = Array.Empty<OverlayDisplayItem>();

        public void Show(Point anchorCenter, OverlayDirection direction, IReadOnlyList<OverlayDisplayItem> items)
        {
        }

        public void Update(Point anchorCenter, OverlayDirection direction, IReadOnlyList<OverlayDisplayItem> items)
        {
            UpdateCallCount++;
            LastAnchorCenter = anchorCenter;
            LastDirection = direction;
            LastItems = items;
        }

        public void SavePreview(string outputPath)
        {
        }

        public void Hide()
        {
        }

        public void Dispose()
        {
        }
    }
}
