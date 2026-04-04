namespace DesktopOrganizer.Core.Watchers;

public sealed class ConfigFileWatcher : IDisposable
{
    private readonly string _configPath;
    private readonly FileSystemWatcher _watcher;

    public ConfigFileWatcher(string configPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(configPath);

        _configPath = Path.GetFullPath(configPath);
        _watcher = new FileSystemWatcher(Path.GetDirectoryName(_configPath) ?? ".", Path.GetFileName(_configPath))
        {
            IncludeSubdirectories = false,
            NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.CreationTime,
        };

        _watcher.Created += (_, args) => RaiseChanged(args.FullPath);
        _watcher.Changed += (_, args) => RaiseChanged(args.FullPath);
        _watcher.Renamed += (_, args) => RaiseChanged(args.FullPath);
    }

    public event EventHandler<ConfigFileChangedEvent>? ConfigChanged;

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

    private void RaiseChanged(string fullPath)
    {
        if (!string.Equals(Path.GetFullPath(fullPath), _configPath, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        ConfigChanged?.Invoke(this, new ConfigFileChangedEvent(_configPath, DateTimeOffset.UtcNow));
    }
}
