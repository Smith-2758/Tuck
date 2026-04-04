namespace DesktopOrganizer.Shared.Configuration;

public sealed record GlobalSettings(
    bool LaunchAtStartup,
    bool MinimizeToTray,
    int AnimationDurationMs,
    int ItemSpacingPx,
    LogLevel LogLevel,
    CollapseMode CollapseModeDefault,
    ExpandDirection ExpandDirectionDefault,
    bool ShowExpandedAppNames = false);
