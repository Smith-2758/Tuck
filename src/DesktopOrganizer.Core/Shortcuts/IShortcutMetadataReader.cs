namespace DesktopOrganizer.Core.Shortcuts;

public interface IShortcutMetadataReader
{
    ShortcutTargetMetadata Read(string shortcutPath);
}
