using DesktopOrganizer.Shared.Configuration;
using System.Diagnostics;
using System.Text;

namespace DesktopOrganizer.Core.Tests.Bootstrap;

public sealed class CoreHotReloadProcessTests : IDisposable
{
    private readonly string _tempDirectory;
    private readonly string _desktopDirectory;
    private readonly string _configPath;

    public CoreHotReloadProcessTests()
    {
        _tempDirectory = Path.Combine(Path.GetTempPath(), "desktop-organizer-core-process-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDirectory);
        _desktopDirectory = Path.Combine(_tempDirectory, "Desktop");
        Directory.CreateDirectory(_desktopDirectory);
        _configPath = Path.Combine(_tempDirectory, "desktop-organizer.json");
    }

    [Fact]
    public async Task WaitForOutputAsync_times_out_without_waiting_for_process_exit()
    {
        using var process = StartSleeperProcess();

        var waitTask = process.WaitForOutputAsync("core config-reload runtime=grp-office", TimeSpan.FromMilliseconds(300));
        var completed = await Task.WhenAny(waitTask, Task.Delay(TimeSpan.FromSeconds(2)));

        Assert.Same(waitTask, completed);
        await Assert.ThrowsAsync<TimeoutException>(async () => await waitTask);
    }

    [Fact]
    public async Task WaitForOutputAsync_captures_marker_written_right_before_process_exit()
    {
        using var process = StartImmediateExitProcess("core config-reload runtime=grp-office");

        var output = await process.WaitForOutputAsync("core config-reload runtime=grp-office", TimeSpan.FromSeconds(2));

        Assert.Contains("core config-reload runtime=grp-office", output);
    }

    [Fact]
    public async Task Core_process_logs_config_reload_after_atomic_config_replace()
    {
        await new ConfigStore(_configPath).SaveAsync(CreateConfig("Office", ExpandDirection.Right, CollapseMode.AutoOnLeaveOrBlankClick, "Word", "Word.lnk", @"C:\Apps\Word.exe"), CancellationToken.None);

        using var process = StartCoreProcess(_configPath);

        await process.WaitForOutputAsync("core config-watcher active", TimeSpan.FromSeconds(10));

        var tmpPath = _configPath + ".tmp";
        await new ConfigStore(tmpPath).SaveAsync(CreateConfig("Office Reloaded", ExpandDirection.Left, CollapseMode.ManualByWheel, "Excel", "Excel.lnk", @"C:\Apps\Excel.exe"), CancellationToken.None);
        File.Move(tmpPath, _configPath, overwrite: true);

        var output = await process.WaitForOutputAsync("core config-reload runtime=grp-office", TimeSpan.FromSeconds(10));

        Assert.Contains("core config-reload runtime=grp-office", output);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDirectory))
        {
            Directory.Delete(_tempDirectory, recursive: true);
        }
    }

    private static ObservedProcess StartCoreProcess(string configPath)
    {
        var exePath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "DesktopOrganizer.Core", "bin", "Debug", "net8.0-windows", "DesktopOrganizer.Core.exe"));
        Assert.True(File.Exists(exePath), $"Core executable not found at '{exePath}'.");

        var startInfo = new ProcessStartInfo
        {
            FileName = exePath,
            Arguments = "m0-demo",
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        startInfo.Environment["DESKTOP_ORGANIZER_CONFIG_PATH"] = configPath;
        startInfo.Environment["DESKTOP_ORGANIZER_SKIP_SHELL_INTEGRATION"] = "1";

        var process = new Process { StartInfo = startInfo };
        Assert.True(process.Start());
        return new ObservedProcess(process);
    }

    private static ObservedProcess StartSleeperProcess()
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = "powershell",
            Arguments = "-NoProfile -Command \"Write-Output 'startup'; Start-Sleep -Seconds 10\"",
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };

        var process = new Process { StartInfo = startInfo };
        Assert.True(process.Start());
        return new ObservedProcess(process);
    }

    private static ObservedProcess StartImmediateExitProcess(string line)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = "powershell",
            Arguments = $"-NoProfile -Command \"Write-Output '{line}'; exit 0\"",
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };

        var process = new Process { StartInfo = startInfo };
        Assert.True(process.Start());
        return new ObservedProcess(process);
    }

    private AppConfig CreateConfig(string groupName, ExpandDirection direction, CollapseMode collapseMode, string itemName, string shortcutName, string targetPath)
    {
        return new AppConfig(
            "1.0.0",
            "1.0.0",
            new GlobalSettings(true, true, 180, 24, LogLevel.Info, CollapseMode.AutoOnLeaveOrBlankClick, ExpandDirection.Right),
            [
                new GroupConfig(
                    "grp-office",
                    groupName,
                    true,
                    direction,
                    collapseMode,
                    new AnchorPolicy(AnchorSource.FirstItem, true, true),
                    new DesktopBinding(_desktopDirectory, Path.Combine(_desktopDirectory, shortcutName), shortcutName, targetPath),
                    [new ItemConfig($"item-{itemName.ToLowerInvariant()}", itemName, ItemType.Shortcut, Path.Combine(_desktopDirectory, shortcutName), targetPath, string.Empty, Path.GetDirectoryName(targetPath), IconSource.Shortcut, true, 0)],
                    new RuntimeState(GroupHealthStatus.Healthy, null, null, null, null, null, false, null))
            ]);
    }

    private sealed class ObservedProcess : IDisposable
    {
        private readonly Process _process;
        private readonly StringBuilder _output = new();
        private readonly StringBuilder _errors = new();
        private readonly object _sync = new();

        public ObservedProcess(Process process)
        {
            _process = process;
            _process.OutputDataReceived += HandleOutputDataReceived;
            _process.ErrorDataReceived += HandleErrorDataReceived;
            _process.BeginOutputReadLine();
            _process.BeginErrorReadLine();
        }

        public async Task<string> WaitForOutputAsync(string marker, TimeSpan timeout)
        {
            var deadline = DateTimeOffset.UtcNow + timeout;

            while (DateTimeOffset.UtcNow < deadline)
            {
                lock (_sync)
                {
                    var snapshot = _output.ToString();
                    if (snapshot.Contains(marker, StringComparison.Ordinal))
                    {
                        return snapshot;
                    }
                }

                if (_process.HasExited)
                {
                    break;
                }

                await Task.Delay(100);
            }

            throw new TimeoutException($"Timed out waiting for process output marker '{marker}'. Output so far: {GetOutputSnapshot()}\nErrors: {GetErrorSnapshot()}");
        }

        public void Dispose()
        {
            _process.OutputDataReceived -= HandleOutputDataReceived;
            _process.ErrorDataReceived -= HandleErrorDataReceived;

            if (!_process.HasExited)
            {
                _process.Kill(entireProcessTree: true);
                _process.WaitForExit();
            }

            _process.Dispose();
        }

        private void HandleOutputDataReceived(object? sender, DataReceivedEventArgs e)
        {
            if (e.Data is null)
            {
                return;
            }

            lock (_sync)
            {
                _output.AppendLine(e.Data);
            }
        }

        private void HandleErrorDataReceived(object? sender, DataReceivedEventArgs e)
        {
            if (e.Data is null)
            {
                return;
            }

            lock (_sync)
            {
                _errors.AppendLine(e.Data);
            }
        }

        private string GetOutputSnapshot()
        {
            lock (_sync)
            {
                return _output.ToString();
            }
        }

        private string GetErrorSnapshot()
        {
            lock (_sync)
            {
                return _errors.ToString();
            }
        }
    }
}
