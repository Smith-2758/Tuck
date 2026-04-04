using System.Windows.Media;

namespace DesktopOrganizer.Dashboard.Services;

public interface IShortcutIconResolver
{
    ImageSource? ResolveIcon(string? shortcutPath, string targetPath);
}
