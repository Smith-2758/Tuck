using DesktopOrganizer.Core.Desktop;
using DesktopOrganizer.Core.Groups;
using DesktopOrganizer.Core.Input;
using DesktopOrganizer.Core.Overlay;
using DesktopOrganizer.Core.ShellIntegration;
using DesktopOrganizer.Core.Shortcuts;
using DesktopOrganizer.Core.Tray;
using DesktopOrganizer.Core.Watchers;
using DesktopOrganizer.Shared.Configuration;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Windows.Forms;

namespace DesktopOrganizer.Core.Bootstrap;

public sealed class CoreHost : IDisposable
{
    private readonly CoreRuntimeOptions _options;
    private readonly TextWriter _writer;
    private readonly ConfiguredRuntimeLoader _configuredRuntimeLoader;
    private readonly CoreLifecycleController _lifecycleController = new();
    private readonly ShortcutRepairService _shortcutRepairService = new();
    private readonly ShortcutGroupCreationService _shortcutGroupCreationService = new();
    private readonly DesktopContextResolver _desktopContextResolver = new();
    private readonly GroupStateEngine _groupStateEngine = new();
    private readonly ConcurrentQueue<WheelEvent> _pendingWheelEvents = new();
    private readonly object _configReloadSync = new();
    private MouseWheelHook? _mouseWheelHook;
    private DesktopShortcutWatcher? _desktopShortcutWatcher;
    private ConfigFileWatcher? _configFileWatcher;
    private IOverlayController? _overlayController;
    private string? _activeConfigPath;
    private AppConfig? _activeConfig;
    private IReadOnlyList<ConfiguredGroupRuntime> _configuredRuntimes = Array.Empty<ConfiguredGroupRuntime>();
    private ConfiguredGroupRuntime? _configuredRuntime;
    private System.Drawing.Point? _lastOverlayAnchorPoint;
    private System.Drawing.Rectangle? _lastOverlayAnchorBounds;
    private bool _configReloadPending;
    private DateTimeOffset _lastConfigReloadSignalAt;

    public CoreHost(CoreRuntimeOptions options, TextWriter writer)
    {
        _options = options;
        _writer = writer;
        _configuredRuntimeLoader = new ConfiguredRuntimeLoader(AppContext.BaseDirectory);
    }

    public int Run()
    {
        return _options.Mode switch
        {
            CoreRuntimeMode.Core => RunCore(),
            CoreRuntimeMode.WheelProbe => RunWheelProbe(),
            CoreRuntimeMode.DesktopProbe => RunDesktopProbe(),
            CoreRuntimeMode.OverlayProbe => RunOverlayProbe(),
            CoreRuntimeMode.M0Demo => RunM0Demo(),
            CoreRuntimeMode.CreateGroupFromShortcut => RunCreateGroupFromShortcut(),
            _ => RunPlaceholder("unknown"),
        };
    }

    public void Dispose()
    {
        DisposeConfigFileWatcher();
        DisposeDesktopShortcutWatcher();
        _overlayController?.Dispose();
        _mouseWheelHook?.Dispose();
    }

    private int RunPlaceholder(string modeName)
    {
        _writer.WriteLine($"{modeName} is reserved for M0 and not wired yet.");
        return 0;
    }

    private int RunCore()
    {
        using var trayController = CreateTrayController();
        trayController.Show();
        return RunConfiguredLoop("core mode active; tray ready.", enableDesktopWatcher: true);
    }

    private int RunWheelProbe()
    {
        using var context = new ApplicationContext();
        using var drainTimer = new System.Windows.Forms.Timer { Interval = 50 };

        _writer.WriteLine("wheel-probe active; press Ctrl+C to stop.");

        ConsoleCancelEventHandler cancelHandler = (_, e) =>
        {
            e.Cancel = true;
            Application.ExitThread();
        };

        Console.CancelKeyPress += cancelHandler;

        _mouseWheelHook = new MouseWheelHook(wheelEvent =>
        {
            _pendingWheelEvents.Enqueue(wheelEvent);
        });

        drainTimer.Tick += (_, _) =>
        {
            while (_pendingWheelEvents.TryDequeue(out var wheelEvent))
            {
                _writer.WriteLine($"wheel delta={wheelEvent.Delta} x={wheelEvent.ScreenX} y={wheelEvent.ScreenY} at={wheelEvent.Timestamp:O}");
            }
        };

        try
        {
            _mouseWheelHook.Install();
            drainTimer.Start();
            Application.Run(context);
            return 0;
        }
        finally
        {
            Console.CancelKeyPress -= cancelHandler;
        }
    }

    private int RunDesktopProbe()
    {
        var icons = _desktopContextResolver.CaptureDesktopIcons();
        _writer.WriteLine($"desktop icons captured={icons.Count}");

        foreach (var icon in icons.Take(10))
        {
            _writer.WriteLine($"icon name={icon.DisplayName} left={icon.Left} top={icon.Top} width={icon.Width} height={icon.Height}");
        }

        if (!GetCursorPos(out var point))
        {
            _writer.WriteLine("cursor query failed");
            return 1;
        }

        var hit = _desktopContextResolver.ResolveAtScreenPoint(point.X, point.Y);
        if (hit is null)
        {
            _writer.WriteLine($"cursor-hit none x={point.X} y={point.Y}");
            return 0;
        }

        _writer.WriteLine($"cursor-hit name={hit.DisplayName} x={point.X} y={point.Y}");
        return 0;
    }

    private int RunOverlayProbe()
    {
        if (!GetCursorPos(out var point))
        {
            _writer.WriteLine("cursor query failed");
            return 1;
        }

        using var context = new ApplicationContext();
        var controller = EnsureOverlayController();
        EventHandler closeHandler = (_, _) => Application.ExitThread();
        controller.Closed += closeHandler;
        var probeItems = new[]
        {
            new OverlayDisplayItem("Probe 1", null),
            new OverlayDisplayItem("Probe 2", null),
            new OverlayDisplayItem("Probe 3", null),
        };

        _writer.WriteLine($"overlay-probe showing at x={point.X} y={point.Y}");
        controller.Show(new System.Drawing.Point(point.X, point.Y), new System.Drawing.Rectangle(0, 0, 64, 64), ResolveOverlayDirection(), probeItems);
        Application.DoEvents();

        var previewPath = Environment.GetEnvironmentVariable("DESKTOP_ORGANIZER_OVERLAY_CAPTURE_PATH");
        if (!string.IsNullOrWhiteSpace(previewPath))
        {
            controller.SavePreview(previewPath);
            _writer.WriteLine($"overlay-probe preview={previewPath}");
        }

        try
        {
            Application.Run(context);
        }
        finally
        {
            controller.Closed -= closeHandler;
            controller.Hide();
        }

        _writer.WriteLine("overlay-probe completed");
        return 0;
    }

    private int RunM0Demo()
    {
        return RunConfiguredLoop("m0-demo active; move cursor over a desktop icon and send mouse wheel. Press Ctrl+C to stop.", enableDesktopWatcher: false);
    }

    private int RunCreateGroupFromShortcut()
    {
        if (string.IsNullOrWhiteSpace(_options.ConfigPath) || string.IsNullOrWhiteSpace(_options.ShortcutPath))
        {
            _writer.WriteLine("shortcut-group missing config-path or shortcut-path.");
            return 1;
        }

        try
        {
            var result = _shortcutGroupCreationService
                .CreateGroupAsync(_options.ConfigPath, _options.ShortcutPath, CancellationToken.None)
                .GetAwaiter()
                .GetResult();

            _writer.WriteLine(result.Message);
            return 0;
        }
        catch (Exception ex)
        {
            _writer.WriteLine($"shortcut-group failed message={ex.Message}");
            return 1;
        }
    }

    private int RunConfiguredLoop(string activeMessage, bool enableDesktopWatcher)
    {
        using var context = new ApplicationContext();
        using var drainTimer = new System.Windows.Forms.Timer { Interval = 50 };

        EnsureConfiguredStateLoaded();
        if (_configuredRuntimes.Count == 0)
        {
            _writer.WriteLine("m0-demo no enabled group available.");
            return 1;
        }

        if (enableDesktopWatcher)
        {
            StartDesktopShortcutWatcher();
        }

        EnsureDesktopShortcutContextMenuRegistered();
        StartConfigFileWatcher();

        _writer.WriteLine(activeMessage);

        ConsoleCancelEventHandler cancelHandler = (_, e) =>
        {
            e.Cancel = true;
            Application.ExitThread();
        };

        Console.CancelKeyPress += cancelHandler;

        _mouseWheelHook = new MouseWheelHook(wheelEvent =>
        {
            _pendingWheelEvents.Enqueue(wheelEvent);
        });

        drainTimer.Tick += (_, _) =>
        {
            HandleQueuedConfigReload();
            DrainDemoQueue();
        };

        try
        {
            _mouseWheelHook.Install();
            drainTimer.Start();
            Application.Run(context);
            return 0;
        }
        finally
        {
            DisposeDesktopShortcutWatcher();
            DisposeConfigFileWatcher();
            Console.CancelKeyPress -= cancelHandler;
        }
    }

    private void DrainDemoQueue()
    {
        if (_lifecycleController.IsPaused)
        {
            while (_pendingWheelEvents.TryDequeue(out _))
            {
            }

            return;
        }

        MaintainAutoOverlayVisibility();

        while (_pendingWheelEvents.TryDequeue(out var wheelEvent))
        {
            var hit = _desktopContextResolver.ResolveAtScreenPoint(wheelEvent.ScreenX, wheelEvent.ScreenY);
            if (hit is null)
            {
                _writer.WriteLine($"m0-demo miss x={wheelEvent.ScreenX} y={wheelEvent.ScreenY} delta={wheelEvent.Delta}");
                continue;
            }

            var runtime = ResolveRuntimeForHit(hit);
            if (runtime is null)
            {
                _writer.WriteLine($"m0-demo non-anchor hit name={hit.DisplayName} x={wheelEvent.ScreenX} y={wheelEvent.ScreenY} delta={wheelEvent.Delta}");
                continue;
            }

            _configuredRuntime = runtime;
            var state = _groupStateEngine.ApplyWheelDelta(runtime.Session, wheelEvent.Delta);
            _writer.WriteLine($"m0-demo hit name={hit.DisplayName} x={wheelEvent.ScreenX} y={wheelEvent.ScreenY} delta={wheelEvent.Delta}");

            if (state != GroupVisualState.Expanded)
            {
                _overlayController?.Hide();
                continue;
            }

            ShowOverlayProbe(hit);
        }
    }

    private void MaintainAutoOverlayVisibility()
    {
        if (_configuredRuntime is null
            || _configuredRuntime.Session.CollapseMode != CollapseMode.AutoOnLeaveOrBlankClick
            || _overlayController?.IsVisible != true)
        {
            return;
        }

        var cursorPoint = Cursor.Position;
        var hoverHit = _desktopContextResolver.ResolveAtScreenPoint(cursorPoint.X, cursorPoint.Y);
        if (ShouldKeepAutoOverlayVisible(cursorPoint, hoverHit))
        {
            return;
        }

        if (_groupStateEngine.CollapseOnLeave(_configuredRuntime.Session))
        {
            _overlayController.Hide();
        }
    }

    private void ShowOverlayProbe(DesktopIconSnapshot hit)
    {
        var anchorPoint = ResolveOverlayAnchorCenter(hit);
        var anchorBounds = BuildOverlayAnchorBounds(hit);
        _lastOverlayAnchorPoint = anchorPoint;
        _lastOverlayAnchorBounds = anchorBounds;
        var configuredDirection = _configuredRuntime?.Session.ExpandDirection switch
        {
            ExpandDirection.Left => OverlayDirection.Left,
            ExpandDirection.Center => OverlayDirection.Center,
            _ => ResolveOverlayDirection(),
        };

        var controller = EnsureOverlayController();
        var displayItems = BuildOverlayDisplayItems();
        _writer.WriteLine($"m0-demo overlay-show x={anchorPoint.X} y={anchorPoint.Y}");

        if (controller.IsVisible)
        {
            controller.Update(anchorPoint, anchorBounds, configuredDirection, displayItems);
            return;
        }

        controller.Show(anchorPoint, anchorBounds, configuredDirection, displayItems);

        var previewPath = Environment.GetEnvironmentVariable("DESKTOP_ORGANIZER_OVERLAY_CAPTURE_PATH");
        if (!string.IsNullOrWhiteSpace(previewPath))
        {
            controller.SavePreview(previewPath);
        }
    }

    private void HandleOverlayChildInvoked(int childIndex)
    {
        var runtime = _configuredRuntime;
        var target = ResolveLaunchTargetForChildIndex(runtime, childIndex);
        if (runtime is null || target is null)
        {
            return;
        }

        Process.Start(new ProcessStartInfo
        {
            FileName = target.TargetPath,
            Arguments = target.Arguments,
            WorkingDirectory = target.WorkingDirectory ?? string.Empty,
            UseShellExecute = false,
            CreateNoWindow = true,
        });

        _groupStateEngine.HandleLaunch(runtime.Session, collapseAfterLaunch: true);
        _writer.WriteLine($"m0-demo child-launch target={target.TargetPath}");
        _overlayController?.Hide();
    }

    private void EnsureConfiguredStateLoaded()
    {
        if (_activeConfig is not null)
        {
            return;
        }

        var configuredPath = Environment.GetEnvironmentVariable("DESKTOP_ORGANIZER_CONFIG_PATH");
        var state = _configuredRuntimeLoader.LoadStateAsync(configuredPath, CancellationToken.None).GetAwaiter().GetResult();
        _activeConfigPath = state.ConfigPath;
        _activeConfig = state.Config;
        _configuredRuntimes = state.Runtimes;
        _configuredRuntime = state.Runtime;
    }

    private TrayController CreateTrayController()
    {
        return new TrayController(
            openDashboard: () => _writer.WriteLine("tray open-dashboard requested"),
            lifecycleController: _lifecycleController,
            exitCore: Application.ExitThread);
    }

    private void StartDesktopShortcutWatcher()
    {
        if (_desktopShortcutWatcher is not null || _activeConfig is null || _configuredRuntime is null)
        {
            return;
        }

        var group = _activeConfig.Groups.FirstOrDefault(candidate => string.Equals(candidate.Id, _configuredRuntime.Session.GroupId, StringComparison.Ordinal));
        if (group is null)
        {
            return;
        }

        var desktopFolder = Environment.ExpandEnvironmentVariables(group.DesktopBinding.DesktopFolder);
        if (!Directory.Exists(desktopFolder))
        {
            _writer.WriteLine($"core watcher skipped missing-desktop path={desktopFolder}");
            return;
        }

        _desktopShortcutWatcher = new DesktopShortcutWatcher(desktopFolder);
        _desktopShortcutWatcher.ShortcutChanged += HandleDesktopShortcutChanged;
        _desktopShortcutWatcher.Start();
        _writer.WriteLine($"core watcher active path={desktopFolder}");
    }

    private void EnsureDesktopShortcutContextMenuRegistered()
    {
        if (string.Equals(Environment.GetEnvironmentVariable("DESKTOP_ORGANIZER_SKIP_SHELL_INTEGRATION"), "1", StringComparison.Ordinal))
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(_activeConfigPath))
        {
            return;
        }

        try
        {
            var registrar = new DesktopShortcutContextMenuRegistrar();
            registrar.EnsureRegistered(ResolveExecutablePath(), _activeConfigPath);
            _writer.WriteLine("core shell-context-menu active");
        }
        catch (Exception ex)
        {
            _writer.WriteLine($"core shell-context-menu failed message={ex.Message}");
        }
    }

    private void StartConfigFileWatcher()
    {
        if (_configFileWatcher is not null || string.IsNullOrWhiteSpace(_activeConfigPath))
        {
            return;
        }

        _configFileWatcher = new ConfigFileWatcher(_activeConfigPath);
        _configFileWatcher.ConfigChanged += HandleConfigFileChanged;
        _configFileWatcher.Start();
        _writer.WriteLine($"core config-watcher active path={_activeConfigPath}");
    }

    private void DisposeDesktopShortcutWatcher()
    {
        if (_desktopShortcutWatcher is null)
        {
            return;
        }

        _desktopShortcutWatcher.ShortcutChanged -= HandleDesktopShortcutChanged;
        _desktopShortcutWatcher.Dispose();
        _desktopShortcutWatcher = null;
    }

    private void DisposeConfigFileWatcher()
    {
        if (_configFileWatcher is null)
        {
            return;
        }

        _configFileWatcher.ConfigChanged -= HandleConfigFileChanged;
        _configFileWatcher.Dispose();
        _configFileWatcher = null;
    }

    private void RestartDesktopShortcutWatcher()
    {
        DisposeDesktopShortcutWatcher();
        StartDesktopShortcutWatcher();
    }

    private void HandleConfigFileChanged(object? sender, ConfigFileChangedEvent change)
    {
        if (_lifecycleController.IsPaused)
        {
            return;
        }

        lock (_configReloadSync)
        {
            _configReloadPending = true;
            _lastConfigReloadSignalAt = change.Timestamp;
        }
    }

    private void HandleDesktopShortcutChanged(object? sender, DesktopShortcutWatchEvent change)
    {
        if (_lifecycleController.IsPaused
            || _activeConfig is null
            || _configuredRuntime is null
            || string.IsNullOrWhiteSpace(_activeConfigPath))
        {
            return;
        }

        try
        {
            var outcome = _shortcutRepairService
                .HandleShortcutChangeAsync(_activeConfigPath, _activeConfig, _configuredRuntime, change, CancellationToken.None)
                .GetAwaiter()
                .GetResult();

            if (!outcome.Persisted)
            {
                return;
            }

            _activeConfig = outcome.UpdatedConfig;
            _configuredRuntime = GroupSessionFactory.CreateFirstEnabled(_activeConfig);
            _writer.WriteLine($"shortcut-repair action={outcome.PromotionResult.Action} target={outcome.PromotionResult.ReplacementItem?.TargetPath ?? "<none>"}");
        }
        catch (ConfigStoreException ex)
        {
            _writer.WriteLine($"shortcut-repair failed message={ex.Message}");
        }
    }

    private void HandleQueuedConfigReload()
    {
        lock (_configReloadSync)
        {
            if (!_configReloadPending)
            {
                return;
            }

            if (DateTimeOffset.UtcNow - _lastConfigReloadSignalAt < TimeSpan.FromMilliseconds(150))
            {
                return;
            }

            _configReloadPending = false;
        }

        try
        {
            var nextState = _configuredRuntimeLoader.LoadStateAsync(_activeConfigPath, CancellationToken.None).GetAwaiter().GetResult();
            var currentState = _activeConfigPath is null || _activeConfig is null
                ? null
                : new LoadedConfiguredState(_activeConfigPath, _activeConfig, _configuredRuntimes, _configuredRuntime);
            var refreshedActiveRuntime = ResolveReloadRuntime(nextState.Runtimes, _configuredRuntime?.Session.GroupId);
            var reloadState = nextState with { Runtime = refreshedActiveRuntime };
            var plan = RuntimeReloadPlanner.CreatePlan(currentState, reloadState, _overlayController?.IsVisible == true);

            _activeConfigPath = nextState.ConfigPath;
            _activeConfig = nextState.Config;
            _configuredRuntimes = nextState.Runtimes;
            _configuredRuntime = refreshedActiveRuntime ?? nextState.Runtime;

            switch (plan.WatcherAction)
            {
                case RuntimeWatcherAction.RestartDesktopWatcher:
                    RestartDesktopShortcutWatcher();
                    break;
                case RuntimeWatcherAction.StopDesktopWatcher:
                    DisposeDesktopShortcutWatcher();
                    break;
            }

            if (plan.OverlayAction == RuntimeOverlayAction.HideOverlay)
            {
                _overlayController?.Hide();
            }
            else if (plan.OverlayAction == RuntimeOverlayAction.RefreshVisibleOverlay
                && _lastOverlayAnchorPoint is System.Drawing.Point anchorPoint
                && _lastOverlayAnchorBounds is System.Drawing.Rectangle anchorBounds
                && _overlayController?.IsVisible == true)
            {
                _overlayController.Update(anchorPoint, anchorBounds, plan.OverlayDirection, plan.OverlayItems);
            }

            _writer.WriteLine($"core config-reload runtime={(_configuredRuntime is null ? "none" : _configuredRuntime.Session.GroupId)} watcher={plan.WatcherAction} overlay={plan.OverlayAction}");
        }
        catch (ConfigStoreException ex)
        {
            _writer.WriteLine($"core config-reload failed message={ex.Message}");
        }
    }

    private static ConfiguredGroupRuntime? ResolveReloadRuntime(IReadOnlyList<ConfiguredGroupRuntime> runtimes, string? preferredGroupId)
    {
        if (!string.IsNullOrWhiteSpace(preferredGroupId))
        {
            var matchingRuntime = runtimes.FirstOrDefault(runtime => string.Equals(runtime.Session.GroupId, preferredGroupId, StringComparison.Ordinal));
            if (matchingRuntime is not null)
            {
                return matchingRuntime;
            }
        }

        return runtimes.FirstOrDefault();
    }

    private IOverlayController EnsureOverlayController()
    {
        if (_overlayController is not null)
        {
            return _overlayController;
        }

        _overlayController = new OverlayWindowController();
        _overlayController.ChildInvoked += HandleOverlayChildInvoked;
        _overlayController.Closed += HandleOverlayClosed;
        return _overlayController;
    }

    private void HandleOverlayClosed(object? sender, EventArgs e)
    {
        _writer.WriteLine("m0-demo overlay-closed");
        _lastOverlayAnchorPoint = null;
        _lastOverlayAnchorBounds = null;
        if (_configuredRuntime is not null)
        {
            _configuredRuntime.Session.VisualState = GroupVisualState.Idle;
        }
    }

    private IReadOnlyList<OverlayDisplayItem> BuildOverlayDisplayItems()
    {
        if (_configuredRuntime is null)
        {
            return Array.Empty<OverlayDisplayItem>();
        }

        var showExpandedAppNames = _activeConfig?.GlobalSettings.ShowExpandedAppNames ?? true;

        return _configuredRuntime.LaunchTargets
            .Skip(1)
            .Select(item => new OverlayDisplayItem(showExpandedAppNames ? item.Name : string.Empty, item.ShortcutPath ?? item.TargetPath))
            .ToArray();
    }

    private bool ShouldKeepAutoOverlayVisible(Point screenPoint, DesktopIconSnapshot? hoverHit)
    {
        if (_configuredRuntime is null || _overlayController?.IsVisible != true)
        {
            return false;
        }

        if (hoverHit is not null && IsAnchorHit(_configuredRuntime, hoverHit))
        {
            return true;
        }

        return _overlayController.ContainsScreenPoint(screenPoint);
    }

    private static bool IsAnchorHit(ConfiguredGroupRuntime runtime, DesktopIconSnapshot hit)
    {
        var anchorItem = runtime.LaunchTargets.FirstOrDefault();
        if (anchorItem is null)
        {
            return false;
        }

        var anchorNames = new[]
        {
            anchorItem.Name,
            anchorItem.ShortcutPath is null ? null : Path.GetFileNameWithoutExtension(anchorItem.ShortcutPath),
            anchorItem.ShortcutPath is null ? null : Path.GetFileName(anchorItem.ShortcutPath),
        };

        return anchorNames
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Any(name => string.Equals(name, hit.DisplayName, StringComparison.OrdinalIgnoreCase));
    }

    private static ItemConfig? ResolveLaunchTargetForChildIndex(ConfiguredGroupRuntime? runtime, int childIndex)
    {
        if (runtime is null || childIndex < 0)
        {
            return null;
        }

        return runtime.LaunchTargets.Skip(1).ElementAtOrDefault(childIndex);
    }

    private ConfiguredGroupRuntime? ResolveRuntimeForHit(DesktopIconSnapshot hit)
    {
        return _configuredRuntimes.FirstOrDefault(runtime => IsAnchorHit(runtime, hit));
    }

    private static System.Drawing.Rectangle BuildOverlayAnchorBounds(DesktopIconSnapshot hit)
    {
        return new System.Drawing.Rectangle(0, 0, Math.Max(hit.Width, 1), Math.Max(hit.Height, 1));
    }

    private static System.Drawing.Point ResolveOverlayAnchorCenter(DesktopIconSnapshot hit)
    {
        return new System.Drawing.Point(hit.Left + (hit.Width / 2), hit.Top + (hit.Height / 2));
    }

    private static OverlayDirection ResolveOverlayDirection()
    {
        var rawDirection = Environment.GetEnvironmentVariable("DESKTOP_ORGANIZER_OVERLAY_DIRECTION");
        return rawDirection?.Trim().ToLowerInvariant() switch
        {
            "left" => OverlayDirection.Left,
            "center" => OverlayDirection.Center,
            _ => OverlayDirection.Right,
        };
    }

    private static string ResolveExecutablePath()
    {
        var appHostPath = Path.Combine(AppContext.BaseDirectory, "DesktopOrganizer.Core.exe");
        if (File.Exists(appHostPath))
        {
            return appHostPath;
        }

        return Environment.ProcessPath ?? appHostPath;
    }

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct CursorPoint
    {
        public int X;
        public int Y;
    }

    [System.Runtime.InteropServices.DllImport("user32.dll", SetLastError = true)]
    private static extern bool GetCursorPos(out CursorPoint lpPoint);
}
