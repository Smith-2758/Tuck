namespace DesktopOrganizer.Core.Watchers;

public sealed record DesktopShortcutWatchEvent(
    string FullPath,
    DesktopShortcutChangeType ChangeType,
    DateTimeOffset Timestamp,
    string? PreviousFullPath = null);
