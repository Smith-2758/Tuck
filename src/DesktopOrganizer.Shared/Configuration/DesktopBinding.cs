namespace DesktopOrganizer.Shared.Configuration;

public sealed record DesktopBinding(
    string DesktopFolder,
    string? ManagedAnchorShortcutPath,
    string? LastKnownAnchorShortcutName,
    string? LastKnownAnchorTargetPath);
