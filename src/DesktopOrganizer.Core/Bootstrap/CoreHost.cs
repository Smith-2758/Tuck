using DesktopOrganizer.Core.Desktop;
using DesktopOrganizer.Core.Groups;
using DesktopOrganizer.Core.Input;
using DesktopOrganizer.Core.Overlay;
using DesktopOrganizer.Core.Tray;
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
    private readonly DesktopContextResolver _desktopContextResolver = new();
    private readonly GroupStateEngine _groupStateEngine = new();
    private readonly ConcurrentQueue<WheelEvent> _pendingWheelEvents = new();
    private MouseWheelHook? _mouseWheelHook;
    private OverlayProbeForm? _overlayProbeForm;
    private ConfiguredGroupRuntime? _configuredRuntime;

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
            _ => RunPlaceholder("unknown"),
        };
    }

    public void Dispose()
    {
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
        _writer.WriteLine("core mode active; tray ready.");
        return RunM0Demo();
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
        using var form = new OverlayProbeForm(new System.Drawing.Point(point.X, point.Y), ResolveOverlayDirection());

        form.FormClosed += (_, _) => Application.ExitThread();

        _writer.WriteLine($"overlay-probe showing at x={point.X} y={point.Y}");
        form.Show();
        Application.DoEvents();

        var previewPath = Environment.GetEnvironmentVariable("DESKTOP_ORGANIZER_OVERLAY_CAPTURE_PATH");
        if (!string.IsNullOrWhiteSpace(previewPath))
        {
            form.SavePreview(previewPath);
            _writer.WriteLine($"overlay-probe preview={previewPath}");
        }

        Application.Run(context);
        _writer.WriteLine("overlay-probe completed");
        return 0;
    }

    private int RunM0Demo()
    {
        using var context = new ApplicationContext();
        using var drainTimer = new System.Windows.Forms.Timer { Interval = 50 };

        _configuredRuntime = LoadConfiguredRuntime();
        if (_configuredRuntime is null)
        {
            _writer.WriteLine("m0-demo no enabled group available.");
            return 1;
        }

        _writer.WriteLine("m0-demo active; move cursor over a desktop icon and send mouse wheel. Press Ctrl+C to stop.");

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

        drainTimer.Tick += (_, _) => DrainDemoQueue();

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

    private void DrainDemoQueue()
    {
        if (_lifecycleController.IsPaused)
        {
            while (_pendingWheelEvents.TryDequeue(out _))
            {
            }

            return;
        }

        while (_pendingWheelEvents.TryDequeue(out var wheelEvent))
        {
            var hit = _desktopContextResolver.ResolveAtScreenPoint(wheelEvent.ScreenX, wheelEvent.ScreenY);
            if (hit is null)
            {
                _writer.WriteLine($"m0-demo miss x={wheelEvent.ScreenX} y={wheelEvent.ScreenY} delta={wheelEvent.Delta}");
                continue;
            }

            _groupStateEngine.BeginExpand(_configuredRuntime!.Session);
            _writer.WriteLine($"m0-demo hit name={hit.DisplayName} x={wheelEvent.ScreenX} y={wheelEvent.ScreenY} delta={wheelEvent.Delta}");
            ShowOverlayProbe(new System.Drawing.Point(wheelEvent.ScreenX, wheelEvent.ScreenY));
        }
    }

    private void ShowOverlayProbe(System.Drawing.Point anchorPoint)
    {
        if (_overlayProbeForm is not null)
        {
            return;
        }

        var configuredDirection = _configuredRuntime?.Session.ExpandDirection switch
        {
            ExpandDirection.Left => OverlayDirection.Left,
            ExpandDirection.Center => OverlayDirection.Center,
            _ => ResolveOverlayDirection(),
        };

        _overlayProbeForm = new OverlayProbeForm(anchorPoint, configuredDirection);
        _writer.WriteLine($"m0-demo overlay-show x={anchorPoint.X} y={anchorPoint.Y}");
        _overlayProbeForm.ChildInvoked += HandleOverlayChildInvoked;
        _overlayProbeForm.FormClosed += (_, _) =>
        {
            _writer.WriteLine("m0-demo overlay-closed");
            if (_configuredRuntime is not null)
            {
                _configuredRuntime.Session.VisualState = GroupVisualState.Idle;
            }
            _overlayProbeForm = null;
        };

        var previewPath = Environment.GetEnvironmentVariable("DESKTOP_ORGANIZER_OVERLAY_CAPTURE_PATH");
        if (!string.IsNullOrWhiteSpace(previewPath))
        {
            _overlayProbeForm.Load += (_, _) => _overlayProbeForm.SavePreview(previewPath);
        }

        _overlayProbeForm.Show();
    }

    private void HandleOverlayChildInvoked(int childIndex)
    {
        if (_configuredRuntime is null || childIndex < 0 || childIndex >= _configuredRuntime.LaunchTargets.Count)
        {
            return;
        }

        var target = _configuredRuntime.LaunchTargets[childIndex];
        Process.Start(new ProcessStartInfo
        {
            FileName = target.TargetPath,
            Arguments = target.Arguments,
            WorkingDirectory = target.WorkingDirectory ?? string.Empty,
            UseShellExecute = false,
            CreateNoWindow = true,
        });

        _groupStateEngine.HandleLaunch(_configuredRuntime.Session, collapseAfterLaunch: true);
        _writer.WriteLine($"m0-demo child-launch target={target.TargetPath}");
        _overlayProbeForm?.Close();
    }

    private ConfiguredGroupRuntime? LoadConfiguredRuntime()
    {
        var configuredPath = Environment.GetEnvironmentVariable("DESKTOP_ORGANIZER_CONFIG_PATH");
        return _configuredRuntimeLoader.LoadFirstEnabledAsync(configuredPath, CancellationToken.None).GetAwaiter().GetResult();
    }

    private TrayController CreateTrayController()
    {
        return new TrayController(
            openDashboard: () => _writer.WriteLine("tray open-dashboard requested"),
            lifecycleController: _lifecycleController,
            exitCore: Application.ExitThread);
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

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct CursorPoint
    {
        public int X;
        public int Y;
    }

    [System.Runtime.InteropServices.DllImport("user32.dll", SetLastError = true)]
    private static extern bool GetCursorPos(out CursorPoint lpPoint);
}
