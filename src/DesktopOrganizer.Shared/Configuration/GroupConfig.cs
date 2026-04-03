namespace DesktopOrganizer.Shared.Configuration;

public sealed record GroupConfig(
    string Id,
    string Name,
    bool Enabled,
    ExpandDirection ExpandDirection,
    CollapseMode CollapseMode,
    AnchorPolicy AnchorPolicy,
    DesktopBinding DesktopBinding,
    IReadOnlyList<ItemConfig> Items,
    RuntimeState RuntimeState);
