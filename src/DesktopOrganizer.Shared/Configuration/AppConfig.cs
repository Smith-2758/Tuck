namespace DesktopOrganizer.Shared.Configuration;

public sealed record AppConfig(
    string SchemaVersion,
    string AppVersion,
    GlobalSettings GlobalSettings,
    IReadOnlyList<GroupConfig> Groups);
