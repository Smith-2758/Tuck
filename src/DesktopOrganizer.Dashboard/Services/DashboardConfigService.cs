using DesktopOrganizer.Shared.Configuration;
using System.IO;

namespace DesktopOrganizer.Dashboard.Services;

public sealed class DashboardConfigService
{
    private readonly string _configPath;

    public DashboardConfigService(string? configuredPath = null, string? baseDirectory = null)
    {
        _configPath = ResolveConfigPath(configuredPath, baseDirectory ?? AppContext.BaseDirectory);
    }

    public string ConfigPath => _configPath;

    public async Task<AppConfig> LoadAsync(CancellationToken cancellationToken)
    {
        var store = new ConfigStore(_configPath);
        return await store.LoadAsync(cancellationToken);
    }

    public async Task SaveAsync(AppConfig config, CancellationToken cancellationToken)
    {
        var store = new ConfigStore(_configPath);
        await store.SaveAsync(config, cancellationToken);
    }

    public static string ResolveConfigPath(string? configuredPath, string baseDirectory)
    {
        if (!string.IsNullOrWhiteSpace(configuredPath))
        {
            return Path.IsPathRooted(configuredPath)
                ? configuredPath
                : Path.GetFullPath(Path.Combine(baseDirectory, configuredPath));
        }

        for (var current = new DirectoryInfo(baseDirectory); current is not null; current = current.Parent)
        {
            var candidate = Path.Combine(current.FullName, "samples", "desktop-organizer.sample.json");
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        return Path.GetFullPath(Path.Combine(baseDirectory, "desktop-organizer.sample.json"));
    }
}
