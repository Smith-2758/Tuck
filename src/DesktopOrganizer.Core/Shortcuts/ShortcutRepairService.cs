using DesktopOrganizer.Core.Groups;
using DesktopOrganizer.Core.Watchers;
using DesktopOrganizer.Shared.Configuration;

namespace DesktopOrganizer.Core.Shortcuts;

public sealed class ShortcutRepairService
{
    private readonly IShortcutFileWriter _shortcutFileWriter;

    public ShortcutRepairService()
        : this(new WindowsShortcutFileWriter())
    {
    }

    public ShortcutRepairService(IShortcutFileWriter shortcutFileWriter)
    {
        _shortcutFileWriter = shortcutFileWriter;
    }

    public async Task<ShortcutRepairOutcome> HandleShortcutChangeAsync(
        string configPath,
        AppConfig currentConfig,
        ConfiguredGroupRuntime? currentRuntime,
        DesktopShortcutWatchEvent change,
        CancellationToken cancellationToken)
    {
        if (currentRuntime is null || change.ChangeType != DesktopShortcutChangeType.Deleted)
        {
            return CreateNoOp(currentConfig, currentRuntime);
        }

        var currentGroup = currentConfig.Groups.FirstOrDefault(group => string.Equals(group.Id, currentRuntime.Session.GroupId, StringComparison.Ordinal));
        if (currentGroup is null || !PathsEqual(currentGroup.DesktopBinding.ManagedAnchorShortcutPath, change.FullPath))
        {
            return CreateNoOp(currentConfig, currentRuntime);
        }

        var promotionResult = AnchorPromotionPolicy.Evaluate(currentGroup, change.Timestamp);
        if (promotionResult.UpdatedGroup == currentGroup)
        {
            return new ShortcutRepairOutcome(currentConfig, promotionResult, false);
        }

        var updatedGroups = currentConfig.Groups
            .Select(group => string.Equals(group.Id, currentGroup.Id, StringComparison.Ordinal)
                ? promotionResult.UpdatedGroup
                : group)
            .ToArray();

        var updatedConfig = currentConfig with
        {
            Groups = updatedGroups,
        };

        await RepairPhysicalShortcutAsync(promotionResult.UpdatedGroup.DesktopBinding.ManagedAnchorShortcutPath, promotionResult.ReplacementItem, cancellationToken);

        var store = new ConfigStore(configPath);
        await store.SaveAsync(updatedConfig, cancellationToken);

        return new ShortcutRepairOutcome(updatedConfig, promotionResult, true);
    }

    private static ShortcutRepairOutcome CreateNoOp(AppConfig currentConfig, ConfiguredGroupRuntime? currentRuntime)
    {
        var group = currentRuntime is null
            ? null
            : currentConfig.Groups.FirstOrDefault(candidate => string.Equals(candidate.Id, currentRuntime.Session.GroupId, StringComparison.Ordinal));

        var promotionResult = new AnchorPromotionResult(
            AnchorPromotionAction.None,
            group ?? currentConfig.Groups.First(),
            null,
            null);

        return new ShortcutRepairOutcome(currentConfig, promotionResult, false);
    }

    private Task RepairPhysicalShortcutAsync(string? managedAnchorShortcutPath, ItemConfig? replacementItem, CancellationToken cancellationToken)
    {
        if (replacementItem is null || string.IsNullOrWhiteSpace(managedAnchorShortcutPath))
        {
            return Task.CompletedTask;
        }

        var expandedPath = Path.GetFullPath(Environment.ExpandEnvironmentVariables(managedAnchorShortcutPath));
        return _shortcutFileWriter.CreateOrUpdateAsync(expandedPath, replacementItem, cancellationToken);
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
