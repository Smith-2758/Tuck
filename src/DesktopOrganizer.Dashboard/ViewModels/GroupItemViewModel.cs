namespace DesktopOrganizer.Dashboard.ViewModels;

public sealed record GroupItemViewModel(
    string Name,
    string TargetPath,
    string? ShortcutPath,
    bool IsAnchor);
