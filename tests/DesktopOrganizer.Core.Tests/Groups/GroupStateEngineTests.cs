using DesktopOrganizer.Core.Groups;
using DesktopOrganizer.Shared.Configuration;

namespace DesktopOrganizer.Core.Tests.Groups;

public sealed class GroupStateEngineTests
{
    [Fact]
    public void ApplyWheelDelta_expands_session_on_scroll_down()
    {
        var session = new GroupSession("grp-office", CollapseMode.ManualByWheel, ExpandDirection.Right);
        var engine = new GroupStateEngine();

        var state = engine.ApplyWheelDelta(session, delta: -120);

        Assert.Equal(GroupVisualState.Expanded, state);
        Assert.Equal(GroupVisualState.Expanded, session.VisualState);
    }

    [Fact]
    public void ApplyWheelDelta_collapses_expanded_manual_session_on_scroll_up()
    {
        var session = new GroupSession("grp-office", CollapseMode.ManualByWheel, ExpandDirection.Right)
        {
            VisualState = GroupVisualState.Expanded,
        };
        var engine = new GroupStateEngine();

        var state = engine.ApplyWheelDelta(session, delta: 120);

        Assert.Equal(GroupVisualState.Idle, state);
        Assert.Equal(GroupVisualState.Idle, session.VisualState);
    }

    [Fact]
    public void ApplyWheelDelta_keeps_expanded_auto_session_open_on_scroll_up()
    {
        var session = new GroupSession("grp-office", CollapseMode.AutoOnLeaveOrBlankClick, ExpandDirection.Right)
        {
            VisualState = GroupVisualState.Expanded,
        };
        var engine = new GroupStateEngine();

        var state = engine.ApplyWheelDelta(session, delta: 120);

        Assert.Equal(GroupVisualState.Expanded, state);
        Assert.Equal(GroupVisualState.Expanded, session.VisualState);
    }

    [Fact]
    public void BeginExpand_sets_group_to_expanded_when_idle()
    {
        var session = new GroupSession("grp-office", CollapseMode.AutoOnLeaveOrBlankClick, ExpandDirection.Right);
        var engine = new GroupStateEngine();

        var state = engine.BeginExpand(session);

        Assert.Equal(GroupVisualState.Expanded, state);
    }

    [Fact]
    public void CollapseOnLeave_collapses_auto_mode_session()
    {
        var session = new GroupSession("grp-office", CollapseMode.AutoOnLeaveOrBlankClick, ExpandDirection.Right)
        {
            VisualState = GroupVisualState.Expanded,
        };
        var engine = new GroupStateEngine();

        var collapsed = engine.CollapseOnLeave(session);

        Assert.True(collapsed);
        Assert.Equal(GroupVisualState.Idle, session.VisualState);
    }

    [Fact]
    public void CollapseOnLeave_does_not_collapse_manual_mode_session()
    {
        var session = new GroupSession("grp-office", CollapseMode.ManualByWheel, ExpandDirection.Right)
        {
            VisualState = GroupVisualState.Expanded,
        };
        var engine = new GroupStateEngine();

        var collapsed = engine.CollapseOnLeave(session);

        Assert.False(collapsed);
        Assert.Equal(GroupVisualState.Expanded, session.VisualState);
    }

    [Fact]
    public void ToggleByWheel_collapses_expanded_manual_session()
    {
        var session = new GroupSession("grp-office", CollapseMode.ManualByWheel, ExpandDirection.Right)
        {
            VisualState = GroupVisualState.Expanded,
        };
        var engine = new GroupStateEngine();

        var state = engine.ToggleByWheel(session);

        Assert.Equal(GroupVisualState.Idle, state);
        Assert.Equal(GroupVisualState.Idle, session.VisualState);
    }

    [Fact]
    public void ToggleByWheel_keeps_expanded_auto_session_open()
    {
        var session = new GroupSession("grp-office", CollapseMode.AutoOnLeaveOrBlankClick, ExpandDirection.Right)
        {
            VisualState = GroupVisualState.Expanded,
        };
        var engine = new GroupStateEngine();

        var state = engine.ToggleByWheel(session);

        Assert.Equal(GroupVisualState.Expanded, state);
        Assert.Equal(GroupVisualState.Expanded, session.VisualState);
    }

    [Fact]
    public void HandleLaunch_collapses_session_after_child_launch()
    {
        var session = new GroupSession("grp-office", CollapseMode.AutoOnLeaveOrBlankClick, ExpandDirection.Right)
        {
            VisualState = GroupVisualState.Expanded,
        };
        var engine = new GroupStateEngine();

        engine.HandleLaunch(session, collapseAfterLaunch: true);

        Assert.Equal(GroupVisualState.Idle, session.VisualState);
    }
}
