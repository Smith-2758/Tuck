namespace DesktopOrganizer.Dashboard.ViewModels;

public sealed record ShortcutItemDraft(
    string Name,
    string ShortcutPath,
    string TargetPath,
    string Arguments,
    string? WorkingDirectory,
    System.Windows.Media.ImageSource? Icon);
