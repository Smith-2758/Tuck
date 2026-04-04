namespace DesktopOrganizer.Core.Groups;

public sealed class GroupStateEngine
{
    public GroupVisualState ApplyWheelDelta(GroupSession session, int delta)
    {
        if (delta < 0)
        {
            return BeginExpand(session);
        }

        if (delta > 0 && session.CollapseMode == DesktopOrganizer.Shared.Configuration.CollapseMode.ManualByWheel)
        {
            session.VisualState = GroupVisualState.Idle;
        }

        return session.VisualState;
    }

    public GroupVisualState BeginExpand(GroupSession session)
    {
        session.VisualState = GroupVisualState.Expanded;
        return session.VisualState;
    }

    public bool CollapseOnLeave(GroupSession session)
    {
        if (session.VisualState != GroupVisualState.Expanded)
        {
            return false;
        }

        if (session.CollapseMode != DesktopOrganizer.Shared.Configuration.CollapseMode.AutoOnLeaveOrBlankClick)
        {
            return false;
        }

        session.VisualState = GroupVisualState.Idle;
        return true;
    }

    public GroupVisualState ToggleByWheel(GroupSession session)
    {
        return session.VisualState == GroupVisualState.Expanded
            ? ApplyWheelDelta(session, 120)
            : ApplyWheelDelta(session, -120);
    }

    public void HandleLaunch(GroupSession session, bool collapseAfterLaunch)
    {
        if (collapseAfterLaunch)
        {
            session.VisualState = GroupVisualState.Idle;
        }
    }
}
