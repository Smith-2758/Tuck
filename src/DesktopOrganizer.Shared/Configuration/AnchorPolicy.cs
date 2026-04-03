namespace DesktopOrganizer.Shared.Configuration;

public sealed record AnchorPolicy(
    AnchorSource Source,
    bool AllowAutoPromoteOnAnchorMissing,
    bool RespectUserDeletion);
