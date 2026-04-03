using DesktopOrganizer.Core.Watchers;

namespace DesktopOrganizer.Core.Tests.Watchers;

public sealed class DesktopShortcutWatcherTests : IDisposable
{
    private readonly string _desktopDirectory;

    public DesktopShortcutWatcherTests()
    {
        _desktopDirectory = Path.Combine(Path.GetTempPath(), "desktop-organizer-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_desktopDirectory);
    }

    [Fact]
    public async Task Start_raises_deleted_event_for_lnk_files()
    {
        var shortcutPath = Path.Combine(_desktopDirectory, "OfficeAnchor.lnk");
        await File.WriteAllTextAsync(shortcutPath, "anchor", CancellationToken.None);

        using var watcher = new DesktopShortcutWatcher(_desktopDirectory);
        var eventTask = WatchSingleEventAsync(watcher);
        watcher.Start();

        File.Delete(shortcutPath);

        var change = await eventTask;

        Assert.Equal(DesktopShortcutChangeType.Deleted, change.ChangeType);
        Assert.Equal(shortcutPath, change.FullPath);
    }

    [Fact]
    public async Task Start_ignores_non_shortcut_changes()
    {
        using var watcher = new DesktopShortcutWatcher(_desktopDirectory);
        var eventTask = WatchSingleEventAsync(watcher);
        watcher.Start();

        var textPath = Path.Combine(_desktopDirectory, "notes.txt");
        await File.WriteAllTextAsync(textPath, "ignore me", CancellationToken.None);

        var completed = await Task.WhenAny(eventTask, Task.Delay(TimeSpan.FromMilliseconds(750)));

        Assert.NotSame(eventTask, completed);
    }

    public void Dispose()
    {
        if (Directory.Exists(_desktopDirectory))
        {
            Directory.Delete(_desktopDirectory, recursive: true);
        }
    }

    private static async Task<DesktopShortcutWatchEvent> WatchSingleEventAsync(DesktopShortcutWatcher watcher)
    {
        var completionSource = new TaskCompletionSource<DesktopShortcutWatchEvent>(TaskCreationOptions.RunContinuationsAsynchronously);

        void HandleChange(object? sender, DesktopShortcutWatchEvent change)
        {
            completionSource.TrySetResult(change);
        }

        watcher.ShortcutChanged += HandleChange;

        try
        {
            var completed = await Task.WhenAny(completionSource.Task, Task.Delay(TimeSpan.FromSeconds(5)));
            if (completed != completionSource.Task)
            {
                throw new TimeoutException("Timed out waiting for desktop shortcut watcher event.");
            }

            return await completionSource.Task;
        }
        finally
        {
            watcher.ShortcutChanged -= HandleChange;
        }
    }
}
