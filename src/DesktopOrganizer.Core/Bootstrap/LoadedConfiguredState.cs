using DesktopOrganizer.Core.Groups;
using DesktopOrganizer.Shared.Configuration;

namespace DesktopOrganizer.Core.Bootstrap;

public sealed record LoadedConfiguredState(
    string ConfigPath,
    AppConfig Config,
    IReadOnlyList<ConfiguredGroupRuntime> Runtimes,
    ConfiguredGroupRuntime? Runtime);
