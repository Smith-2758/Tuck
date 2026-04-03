using DesktopOrganizer.Core.Desktop;
using DesktopOrganizer.Core.Input;
using DesktopOrganizer.Core.Overlay;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Windows.Forms;

namespace DesktopOrganizer.Core.Bootstrap;

public sealed class CoreHost : IDisposable
{
    private readonly CoreRuntimeOptions _options;
    private readonly TextWriter _writer;
    private readonly DesktopContextResolver _desktopContextResolver = new();
    private readonly ConcurrentQueue<WheelEvent> _pendingWheelEvents = new();
    private static readonly DemoLaunchTarget[] DemoLaunchTargets =
    [
        new("powershell.exe", "-NoLogo -NoProfile -WindowStyle Hidden -Command exit 0"),
        new("powershell.exe", "-NoLogo -NoProfile -WindowStyle Hidden -Command exit 0"),
        new("powershell.exe", "-NoLogo -NoProfile -WindowStyle Hidden -Command exit 0"),
    ];
    private MouseWheelHook? _mouseWheelHook;
    private OverlayProbeForm? _overlayProbeForm;

    public CoreHost(CoreRuntimeOptions options, TextWriter writer)
    {
        _options = options;
        _writer = writer;
    }

    public int Run()
    {
        return _options.Mode switch
        {
            CoreRuntimeMode.Idle => RunIdle(),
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

    private int RunIdle()
    {
        _writer.WriteLine("Core idle mode ready.");
        return 0;
    }

    private int RunPlaceholder(string modeName)
    {
        _writer.WriteLine($"{modeName} is reserved for M0 and not wired yet.");
        return 0;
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
        while (_pendingWheelEvents.TryDequeue(out var wheelEvent))
        {
            var hit = _desktopContextResolver.ResolveAtScreenPoint(wheelEvent.ScreenX, wheelEvent.ScreenY);
            if (hit is null)
            {
                _writer.WriteLine($"m0-demo miss x={wheelEvent.ScreenX} y={wheelEvent.ScreenY} delta={wheelEvent.Delta}");
                continue;
            }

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

        _overlayProbeForm = new OverlayProbeForm(anchorPoint, ResolveOverlayDirection());
        _writer.WriteLine($"m0-demo overlay-show x={anchorPoint.X} y={anchorPoint.Y}");
        _overlayProbeForm.ChildInvoked += HandleOverlayChildInvoked;
        _overlayProbeForm.FormClosed += (_, _) =>
        {
            _writer.WriteLine("m0-demo overlay-closed");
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
        if (childIndex < 0 || childIndex >= DemoLaunchTargets.Length)
        {
            return;
        }

        var target = DemoLaunchTargets[childIndex];
        Process.Start(new ProcessStartInfo
        {
            FileName = target.FileName,
            Arguments = target.Arguments,
            UseShellExecute = false,
            CreateNoWindow = true,
        });

        _writer.WriteLine($"m0-demo child-launch target={target.FileName}");
        _overlayProbeForm?.Close();
    }

    private sealed record DemoLaunchTarget(string FileName, string Arguments);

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
