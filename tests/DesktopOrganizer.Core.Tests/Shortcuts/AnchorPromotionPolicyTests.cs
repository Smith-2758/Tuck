using DesktopOrganizer.Core.Shortcuts;
using DesktopOrganizer.Shared.Configuration;

namespace DesktopOrganizer.Core.Tests.Shortcuts;

public sealed class AnchorPromotionPolicyTests
{
    [Fact]
    public void Evaluate_promotes_next_enabled_item_when_anchor_shortcut_is_missing()
    {
        var group = CreateGroup(
            managedAnchorShortcutPath: @"C:\missing\OfficeAnchor.lnk",
            respectUserDeletion: false,
            anchorSuppressedByUser: false,
            items:
            [
                CreateItem("item-word", "Word", "word.exe", order: 0),
                CreateItem("item-excel", "Excel", "excel.exe", order: 1),
                CreateItem("item-ppt", "PowerPoint", "powerpnt.exe", order: 2),
            ]);

        var result = AnchorPromotionPolicy.Evaluate(group, now: DateTimeOffset.Parse("2026-04-03T15:00:00+00:00"));

        Assert.Equal(AnchorPromotionAction.Promoted, result.Action);
        Assert.NotNull(result.ReplacementItem);
        Assert.Equal("item-excel", result.ReplacementItem!.Id);
        Assert.Equal("OfficeAnchor.lnk", result.UpdatedGroup.DesktopBinding.LastKnownAnchorShortcutName);
        Assert.Equal("excel.exe", result.UpdatedGroup.DesktopBinding.LastKnownAnchorTargetPath);
        Assert.Equal(DateTimeOffset.Parse("2026-04-03T15:00:00+00:00"), result.UpdatedGroup.RuntimeState.LastAnchorValidationAt);
        Assert.Equal(DateTimeOffset.Parse("2026-04-03T15:00:00+00:00"), result.UpdatedGroup.RuntimeState.LastSelfHealAt);
        Assert.Null(result.WarningMessage);
    }

    [Fact]
    public void Evaluate_returns_manual_review_when_anchor_is_suppressed_by_user()
    {
        var group = CreateGroup(
            managedAnchorShortcutPath: @"C:\missing\OfficeAnchor.lnk",
            respectUserDeletion: true,
            anchorSuppressedByUser: true,
            items:
            [
                CreateItem("item-word", "Word", "word.exe", order: 0),
                CreateItem("item-excel", "Excel", "excel.exe", order: 1),
            ]);

        var result = AnchorPromotionPolicy.Evaluate(group, now: DateTimeOffset.Parse("2026-04-03T15:05:00+00:00"));

        Assert.Equal(AnchorPromotionAction.ManualReviewRequired, result.Action);
        Assert.Null(result.ReplacementItem);
        Assert.Contains("suppressed", result.WarningMessage, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(group, result.UpdatedGroup);
    }

    [Fact]
    public void Evaluate_returns_warning_when_no_eligible_replacement_exists()
    {
        var group = CreateGroup(
            managedAnchorShortcutPath: @"C:\missing\OfficeAnchor.lnk",
            respectUserDeletion: false,
            anchorSuppressedByUser: false,
            items:
            [
                CreateItem("item-word", "Word", "word.exe", order: 0),
            ]);

        var result = AnchorPromotionPolicy.Evaluate(group, now: DateTimeOffset.Parse("2026-04-03T15:10:00+00:00"));

        Assert.Equal(AnchorPromotionAction.ManualReviewRequired, result.Action);
        Assert.Null(result.ReplacementItem);
        Assert.Contains("No eligible replacement", result.WarningMessage, StringComparison.Ordinal);
        Assert.Equal(DateTimeOffset.Parse("2026-04-03T15:10:00+00:00"), result.UpdatedGroup.RuntimeState.LastAnchorValidationAt);
        Assert.Null(result.UpdatedGroup.RuntimeState.LastSelfHealAt);
    }

    private static GroupConfig CreateGroup(
        string? managedAnchorShortcutPath,
        bool respectUserDeletion,
        bool anchorSuppressedByUser,
        IReadOnlyList<ItemConfig> items)
    {
        return new GroupConfig(
            "grp-office",
            "Office",
            true,
            ExpandDirection.Right,
            CollapseMode.AutoOnLeaveOrBlankClick,
            new AnchorPolicy(AnchorSource.FirstItem, true, respectUserDeletion),
            new DesktopBinding(@"C:\Users\Test\Desktop", managedAnchorShortcutPath, "Word.lnk", "word.exe"),
            items,
            new RuntimeState(GroupHealthStatus.Healthy, null, null, null, null, null, anchorSuppressedByUser, anchorSuppressedByUser ? DateTimeOffset.Parse("2026-04-03T14:50:00+00:00") : null));
    }

    private static ItemConfig CreateItem(string id, string name, string targetPath, int order)
    {
        return new ItemConfig(
            id,
            name,
            ItemType.Shortcut,
            $@"C:\Users\Test\Desktop\{name}.lnk",
            targetPath,
            string.Empty,
            null,
            IconSource.Shortcut,
            true,
            order);
    }
}
