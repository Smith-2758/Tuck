using DesktopOrganizer.Shared.Configuration;

namespace DesktopOrganizer.Core.Shortcuts;

public sealed record ShortcutRepairOutcome(
    AppConfig UpdatedConfig,
    AnchorPromotionResult PromotionResult,
    bool Persisted);
