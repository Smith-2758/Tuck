namespace DesktopOrganizer.Shared.Configuration;

public sealed record RuntimeState(
    GroupHealthStatus Status,
    DateTimeOffset? LastExpandedAt,
    DateTimeOffset? LastAnchorValidationAt,
    DateTimeOffset? LastSelfHealAt,
    string? LastErrorCode,
    string? LastErrorMessage,
    bool AnchorSuppressedByUser,
    DateTimeOffset? AnchorSuppressedAt);
