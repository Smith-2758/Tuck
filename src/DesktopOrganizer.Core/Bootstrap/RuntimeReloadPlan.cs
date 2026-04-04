using DesktopOrganizer.Core.Overlay;

namespace DesktopOrganizer.Core.Bootstrap;

public enum RuntimeWatcherAction
{
    None,
    RestartDesktopWatcher,
    StopDesktopWatcher,
}

public enum RuntimeOverlayAction
{
    None,
    RefreshVisibleOverlay,
    HideOverlay,
}

public sealed record RuntimeReloadPlan(
    bool ApplyNewState,
    RuntimeWatcherAction WatcherAction,
    RuntimeOverlayAction OverlayAction,
    OverlayDirection OverlayDirection,
    IReadOnlyList<OverlayDisplayItem> OverlayItems);
