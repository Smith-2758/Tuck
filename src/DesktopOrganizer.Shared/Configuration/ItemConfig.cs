namespace DesktopOrganizer.Shared.Configuration;

public sealed record ItemConfig(
    string Id,
    string Name,
    ItemType Type,
    string? ShortcutPath,
    string TargetPath,
    string Arguments,
    string? WorkingDirectory,
    IconSource IconSource,
    bool Enabled,
    int Order);
