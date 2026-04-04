namespace DesktopOrganizer.Core.Watchers;

public sealed record ConfigFileChangedEvent(string FullPath, DateTimeOffset Timestamp);
