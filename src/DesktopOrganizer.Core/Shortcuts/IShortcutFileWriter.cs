using DesktopOrganizer.Shared.Configuration;

namespace DesktopOrganizer.Core.Shortcuts;

public interface IShortcutFileWriter
{
    Task CreateOrUpdateAsync(string shortcutPath, ItemConfig item, CancellationToken cancellationToken);
}
