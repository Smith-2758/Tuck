using DesktopOrganizer.Shared.Configuration;

namespace DesktopOrganizer.Core.Shortcuts;

public sealed record AnchorPromotionResult(
    AnchorPromotionAction Action,
    GroupConfig UpdatedGroup,
    ItemConfig? ReplacementItem,
    string? WarningMessage);
