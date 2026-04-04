using DesktopOrganizer.Core.Groups;
using DesktopOrganizer.Shared.Configuration;

namespace DesktopOrganizer.Core.Bootstrap;

public sealed class ConfiguredRuntimeLoader
{
    private readonly string _baseDirectory;

    public ConfiguredRuntimeLoader(string baseDirectory)
    {
        _baseDirectory = baseDirectory;
    }

    public string ResolveConfigPath(string? configuredPath)
    {
        if (!string.IsNullOrWhiteSpace(configuredPath))
        {
            return configuredPath;
        }

        return Path.GetFullPath(Path.Combine(_baseDirectory, "..", "..", "..", "..", "..", "samples", "desktop-organizer.sample.json"));
    }

    public async Task<ConfiguredGroupRuntime?> LoadFirstEnabledAsync(string? configuredPath, CancellationToken cancellationToken)
    {
        var state = await LoadStateAsync(configuredPath, cancellationToken).ConfigureAwait(false);
        return state.Runtime;
    }

    public async Task<LoadedConfiguredState> LoadStateAsync(string? configuredPath, CancellationToken cancellationToken)
    {
        var resolvedPath = ResolveConfigPath(configuredPath);
        var store = new ConfigStore(resolvedPath);
        var config = await store.LoadAsync(cancellationToken).ConfigureAwait(false);
        var runtimes = GroupSessionFactory.CreateEnabled(config);
        var runtime = runtimes.FirstOrDefault();
        return new LoadedConfiguredState(resolvedPath, config, runtimes, runtime);
    }
}
