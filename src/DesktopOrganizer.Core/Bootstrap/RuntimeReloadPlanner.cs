using DesktopOrganizer.Core.Overlay;

namespace DesktopOrganizer.Core.Bootstrap;

public static class RuntimeReloadPlanner
{
    public static RuntimeReloadPlan CreatePlan(LoadedConfiguredState? currentState, LoadedConfiguredState? nextState, bool overlayIsVisible)
    {
        if (currentState?.Runtime is null && nextState?.Runtime is null)
        {
            return new RuntimeReloadPlan(false, RuntimeWatcherAction.None, RuntimeOverlayAction.None, OverlayDirection.Right, Array.Empty<OverlayDisplayItem>());
        }

        if (nextState?.Runtime is null)
        {
            return new RuntimeReloadPlan(false, RuntimeWatcherAction.StopDesktopWatcher, overlayIsVisible ? RuntimeOverlayAction.HideOverlay : RuntimeOverlayAction.None, OverlayDirection.Right, Array.Empty<OverlayDisplayItem>());
        }

        var watcherAction = currentState?.Runtime is null
            ? RuntimeWatcherAction.RestartDesktopWatcher
            : string.Equals(currentState.Runtime.DesktopFolder, nextState.Runtime.DesktopFolder, StringComparison.OrdinalIgnoreCase)
                ? RuntimeWatcherAction.None
                : RuntimeWatcherAction.RestartDesktopWatcher;

        var overlayItems = nextState.Runtime.LaunchTargets
            .Skip(1)
            .Select(item => new OverlayDisplayItem(
                nextState.Config.GlobalSettings.ShowExpandedAppNames ? item.Name : string.Empty,
                item.ShortcutPath ?? item.TargetPath))
            .ToArray();

        var overlayDirection = nextState.Runtime.Session.ExpandDirection switch
        {
            Shared.Configuration.ExpandDirection.Left => OverlayDirection.Left,
            Shared.Configuration.ExpandDirection.Center => OverlayDirection.Center,
            _ => OverlayDirection.Right,
        };

        var runtimeChanged = currentState?.Runtime is null
            || currentState.Runtime.Session.ExpandDirection != nextState.Runtime.Session.ExpandDirection
            || !currentState.Runtime.LaunchTargets.SequenceEqual(nextState.Runtime.LaunchTargets)
            || !string.Equals(currentState.Runtime.DesktopFolder, nextState.Runtime.DesktopFolder, StringComparison.OrdinalIgnoreCase)
            || currentState.Config.GlobalSettings.ShowExpandedAppNames != nextState.Config.GlobalSettings.ShowExpandedAppNames;

        var overlayAction = overlayIsVisible && runtimeChanged
            ? RuntimeOverlayAction.RefreshVisibleOverlay
            : RuntimeOverlayAction.None;

        return new RuntimeReloadPlan(true, watcherAction, overlayAction, overlayDirection, overlayItems);
    }
}
