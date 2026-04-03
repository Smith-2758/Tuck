namespace DesktopOrganizer.Shared.Configuration;

public enum ExpandDirection
{
    Left,
    Right,
    Center,
}

public enum CollapseMode
{
    AutoOnLeaveOrBlankClick,
    ManualByWheel,
}

public enum LogLevel
{
    Error,
    Warn,
    Info,
    Debug,
}

public enum AnchorSource
{
    FirstItem,
}

public enum ItemType
{
    Shortcut,
}

public enum IconSource
{
    Shortcut,
}

public enum GroupHealthStatus
{
    Healthy,
    Warning,
    Error,
}
