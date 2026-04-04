using DesktopOrganizer.Core.Watchers;

namespace DesktopOrganizer.Core.Tests.Watchers;

public sealed class ConfigFileWatcherTests : IDisposable
{
    private readonly string _directory;
    private readonly string _configPath;

    public ConfigFileWatcherTests()
    {
        _directory = Path.Combine(Path.GetTempPath(), "desktop-organizer-config-watch-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_directory);
        _configPath = Path.Combine(_directory, "desktop-organizer.json");
        File.WriteAllText(_configPath, "{}");
    }

    [Fact]
    public async Task Start_raises_event_for_target_config_file_changes()
    {
        using var watcher = new ConfigFileWatcher(_configPath);
        var eventTask = WatchSingleEventAsync(watcher);
        watcher.Start();

        await File.WriteAllTextAsync(_configPath, "{\"version\":1}", CancellationToken.None);

        var change = await eventTask;

        Assert.Equal(_configPath, change.FullPath);
    }

    [Fact]
    public async Task Start_ignores_changes_for_other_files()
    {
        using var watcher = new ConfigFileWatcher(_configPath);
        var eventTask = WatchSingleEventAsync(watcher);
        watcher.Start();

        var otherPath = Path.Combine(_directory, "notes.json");
        await File.WriteAllTextAsync(otherPath, "{}", CancellationToken.None);

        var completed = await Task.WhenAny(eventTask, Task.Delay(TimeSpan.FromMilliseconds(750)));
        Assert.NotSame(eventTask, completed);
    }

    [Fact]
    public async Task Start_raises_event_when_temp_file_is_renamed_into_target_config_path()
    {
        using var watcher = new ConfigFileWatcher(_configPath);
        var eventTask = WatchSingleEventAsync(watcher);
        watcher.Start();

        var tempPath = _configPath + ".tmp";
        await File.WriteAllTextAsync(tempPath, "{\"version\":2}", CancellationToken.None);
        File.Move(tempPath, _configPath, overwrite: true);

        var change = await eventTask;

        Assert.Equal(_configPath, change.FullPath);
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    private static async Task<ConfigFileChangedEvent> WatchSingleEventAsync(ConfigFileWatcher watcher)
    {
        var completionSource = new TaskCompletionSource<ConfigFileChangedEvent>(TaskCreationOptions.RunContinuationsAsynchronously);

        void HandleChange(object? sender, ConfigFileChangedEvent change)
        {
            completionSource.TrySetResult(change);
        }

        watcher.ConfigChanged += HandleChange;

        try
        {
            var completed = await Task.WhenAny(completionSource.Task, Task.Delay(TimeSpan.FromSeconds(5)));
            if (completed != completionSource.Task)
            {
                throw new TimeoutException("Timed out waiting for config file watcher event.");
            }

            return await completionSource.Task;
        }
        finally
        {
            watcher.ConfigChanged -= HandleChange;
        }
    }
}
