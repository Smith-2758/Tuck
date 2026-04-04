namespace DesktopOrganizer.Core.Shortcuts;

public sealed record ShortcutTargetMetadata(
    string Name,
    string ShortcutPath,
    string TargetPath,
    string Arguments,
    string? WorkingDirectory);
