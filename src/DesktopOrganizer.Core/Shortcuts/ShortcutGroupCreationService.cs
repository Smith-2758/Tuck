using DesktopOrganizer.Shared.Configuration;

namespace DesktopOrganizer.Core.Shortcuts;

public sealed class ShortcutGroupCreationService
{
    private readonly IShortcutMetadataReader _shortcutMetadataReader;

    public ShortcutGroupCreationService()
        : this(new WindowsShortcutMetadataReader())
    {
    }

    public ShortcutGroupCreationService(IShortcutMetadataReader shortcutMetadataReader)
    {
        _shortcutMetadataReader = shortcutMetadataReader;
    }

    public async Task<ShortcutGroupCreationResult> CreateGroupAsync(string configPath, string shortcutPath, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(configPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(shortcutPath);

        var normalizedConfigPath = Path.GetFullPath(Environment.ExpandEnvironmentVariables(configPath));
        var normalizedShortcutPath = Path.GetFullPath(Environment.ExpandEnvironmentVariables(shortcutPath));
        var store = new ConfigStore(normalizedConfigPath);
        var config = await store.LoadAsync(cancellationToken).ConfigureAwait(false);

        if (TryFindExistingGroup(config, normalizedShortcutPath, out var existingGroup))
        {
            return new ShortcutGroupCreationResult(existingGroup!.Id, false, $"shortcut-group existing id={existingGroup.Id} name={existingGroup.Name}");
        }

        var shortcut = _shortcutMetadataReader.Read(normalizedShortcutPath);
        var newGroup = BuildGroup(config, shortcut);
        var updatedConfig = config with
        {
            Groups = config.Groups.Concat([newGroup]).ToArray(),
        };

        await store.SaveAsync(updatedConfig, cancellationToken).ConfigureAwait(false);
        return new ShortcutGroupCreationResult(newGroup.Id, true, $"shortcut-group created id={newGroup.Id} name={newGroup.Name}");
    }

    private static bool TryFindExistingGroup(AppConfig config, string shortcutPath, out GroupConfig? existingGroup)
    {
        existingGroup = config.Groups.FirstOrDefault(group =>
            PathsEqual(group.DesktopBinding.ManagedAnchorShortcutPath, shortcutPath)
            || group.Items.Any(item => PathsEqual(item.ShortcutPath, shortcutPath)));

        return existingGroup is not null;
    }

    private static GroupConfig BuildGroup(AppConfig config, ShortcutTargetMetadata shortcut)
    {
        var groupId = $"grp-{Guid.NewGuid():N}"[..12];
        var itemId = $"item-{Guid.NewGuid():N}"[..13];
        var groupName = ResolveUniqueGroupName(config, shortcut.Name);
        var desktopFolder = Path.GetDirectoryName(shortcut.ShortcutPath);

        return new GroupConfig(
            groupId,
            groupName,
            true,
            config.GlobalSettings.ExpandDirectionDefault,
            config.GlobalSettings.CollapseModeDefault,
            new AnchorPolicy(AnchorSource.FirstItem, true, true),
            new DesktopBinding(
                string.IsNullOrWhiteSpace(desktopFolder)
                    ? Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)
                    : desktopFolder,
                shortcut.ShortcutPath,
                Path.GetFileName(shortcut.ShortcutPath),
                shortcut.TargetPath),
            [
                new ItemConfig(
                    itemId,
                    shortcut.Name,
                    ItemType.Shortcut,
                    shortcut.ShortcutPath,
                    shortcut.TargetPath,
                    shortcut.Arguments,
                    shortcut.WorkingDirectory,
                    IconSource.Shortcut,
                    true,
                    0)
            ],
            new RuntimeState(GroupHealthStatus.Healthy, null, null, null, null, null, false, null));
    }

    private static string ResolveUniqueGroupName(AppConfig config, string baseName)
    {
        var candidate = string.IsNullOrWhiteSpace(baseName) ? "New Group" : baseName.Trim();
        if (config.Groups.All(group => !string.Equals(group.Name, candidate, StringComparison.OrdinalIgnoreCase)))
        {
            return candidate;
        }

        for (var suffix = 2; suffix < 1000; suffix++)
        {
            var suffixed = $"{candidate} {suffix}";
            if (config.Groups.All(group => !string.Equals(group.Name, suffixed, StringComparison.OrdinalIgnoreCase)))
            {
                return suffixed;
            }
        }

        return $"{candidate} {Guid.NewGuid():N}";
    }

    private static bool PathsEqual(string? left, string? right)
    {
        if (string.IsNullOrWhiteSpace(left) || string.IsNullOrWhiteSpace(right))
        {
            return false;
        }

        var normalizedLeft = Path.GetFullPath(Environment.ExpandEnvironmentVariables(left));
        var normalizedRight = Path.GetFullPath(Environment.ExpandEnvironmentVariables(right));
        return string.Equals(normalizedLeft, normalizedRight, StringComparison.OrdinalIgnoreCase);
    }
}
