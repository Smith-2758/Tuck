namespace DesktopOrganizer.Core.Watchers;

public sealed class DesktopShortcutWatcher : IDisposable
{
    private readonly FileSystemWatcher _watcher;

    public DesktopShortcutWatcher(string desktopDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(desktopDirectory);

        _watcher = new FileSystemWatcher(desktopDirectory, "*.lnk")
        {
            IncludeSubdirectories = false,
            NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.CreationTime,
        };

        _watcher.Created += (_, args) => RaiseChanged(args.FullPath, DesktopShortcutChangeType.Created);
        _watcher.Changed += (_, args) => RaiseChanged(args.FullPath, DesktopShortcutChangeType.Changed);
        _watcher.Deleted += (_, args) => RaiseChanged(args.FullPath, DesktopShortcutChangeType.Deleted);
        _watcher.Renamed += (_, args) => ShortcutChanged?.Invoke(
            this,
            new DesktopShortcutWatchEvent(args.FullPath, DesktopShortcutChangeType.Renamed, DateTimeOffset.UtcNow, args.OldFullPath));
    }

    public event EventHandler<DesktopShortcutWatchEvent>? ShortcutChanged;

    public void Start()
    {
        _watcher.EnableRaisingEvents = true;
    }

    public void Stop()
    {
        _watcher.EnableRaisingEvents = false;
    }

    public void Dispose()
    {
        _watcher.Dispose();
    }

    private void RaiseChanged(string fullPath, DesktopShortcutChangeType changeType)
    {
        ShortcutChanged?.Invoke(this, new DesktopShortcutWatchEvent(fullPath, changeType, DateTimeOffset.UtcNow));
    }
}
