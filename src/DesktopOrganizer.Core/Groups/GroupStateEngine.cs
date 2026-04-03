namespace DesktopOrganizer.Core.Groups;

public sealed class GroupStateEngine
{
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
        if (session.VisualState == GroupVisualState.Expanded
            && session.CollapseMode != DesktopOrganizer.Shared.Configuration.CollapseMode.ManualByWheel)
        {
            return session.VisualState;
        }

        session.VisualState = session.VisualState == GroupVisualState.Expanded
            ? GroupVisualState.Idle
            : GroupVisualState.Expanded;

        return session.VisualState;
    }

    public void HandleLaunch(GroupSession session, bool collapseAfterLaunch)
    {
        if (collapseAfterLaunch)
        {
            session.VisualState = GroupVisualState.Idle;
        }
    }
}
