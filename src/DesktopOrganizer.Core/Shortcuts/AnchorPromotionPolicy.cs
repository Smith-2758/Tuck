using DesktopOrganizer.Shared.Configuration;

namespace DesktopOrganizer.Core.Shortcuts;

public static class AnchorPromotionPolicy
{
    public static AnchorPromotionResult Evaluate(GroupConfig group, DateTimeOffset now)
    {
        if (group.AnchorPolicy.RespectUserDeletion && group.RuntimeState.AnchorSuppressedByUser)
        {
            return new AnchorPromotionResult(
                AnchorPromotionAction.ManualReviewRequired,
                group,
                null,
                "Anchor promotion is suppressed because the anchor was explicitly suppressed by the user.");
        }

        var validatedGroup = group with
        {
            RuntimeState = group.RuntimeState with
            {
                LastAnchorValidationAt = now,
            },
        };

        if (!group.AnchorPolicy.AllowAutoPromoteOnAnchorMissing)
        {
            return new AnchorPromotionResult(
                AnchorPromotionAction.None,
                validatedGroup,
                null,
                null);
        }

        var anchorPath = group.DesktopBinding.ManagedAnchorShortcutPath;
        if (!string.IsNullOrWhiteSpace(anchorPath) && File.Exists(anchorPath))
        {
            return new AnchorPromotionResult(
                AnchorPromotionAction.None,
                validatedGroup,
                null,
                null);
        }

        var enabledItems = group.Items
            .Where(item => item.Enabled)
            .OrderBy(item => item.Order)
            .ToArray();

        var currentAnchorIndex = ResolveCurrentAnchorIndex(enabledItems, group.DesktopBinding.LastKnownAnchorTargetPath);
        if (enabledItems.Length <= 1 || currentAnchorIndex < 0)
        {
            return new AnchorPromotionResult(
                AnchorPromotionAction.ManualReviewRequired,
                validatedGroup,
                null,
                "No eligible replacement anchor is available.");
        }

        var replacementItem = enabledItems[(currentAnchorIndex + 1) % enabledItems.Length];
        var promotedGroup = validatedGroup with
        {
            DesktopBinding = validatedGroup.DesktopBinding with
            {
                LastKnownAnchorShortcutName = validatedGroup.DesktopBinding.ManagedAnchorShortcutPath is null
                    ? validatedGroup.DesktopBinding.LastKnownAnchorShortcutName
                    : Path.GetFileName(Environment.ExpandEnvironmentVariables(validatedGroup.DesktopBinding.ManagedAnchorShortcutPath)),
                LastKnownAnchorTargetPath = replacementItem.TargetPath,
            },
            RuntimeState = validatedGroup.RuntimeState with
            {
                LastSelfHealAt = now,
            },
        };

        return new AnchorPromotionResult(
            AnchorPromotionAction.Promoted,
            promotedGroup,
            replacementItem,
            null);
    }

    private static int ResolveCurrentAnchorIndex(IReadOnlyList<ItemConfig> enabledItems, string? lastKnownAnchorTargetPath)
    {
        if (!string.IsNullOrWhiteSpace(lastKnownAnchorTargetPath))
        {
            for (var index = 0; index < enabledItems.Count; index++)
            {
                if (string.Equals(enabledItems[index].TargetPath, lastKnownAnchorTargetPath, StringComparison.OrdinalIgnoreCase))
                {
                    return index;
                }
            }
        }

        return enabledItems.Count == 0 ? -1 : 0;
    }
}
