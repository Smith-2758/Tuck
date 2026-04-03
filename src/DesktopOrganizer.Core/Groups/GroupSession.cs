using DesktopOrganizer.Shared.Configuration;

namespace DesktopOrganizer.Core.Groups;

public sealed class GroupSession
{
    public GroupSession(string groupId, CollapseMode collapseMode, ExpandDirection expandDirection)
    {
        GroupId = groupId;
        CollapseMode = collapseMode;
        ExpandDirection = expandDirection;
        VisualState = GroupVisualState.Idle;
    }

    public string GroupId { get; }

    public CollapseMode CollapseMode { get; }

    public ExpandDirection ExpandDirection { get; }

    public GroupVisualState VisualState { get; set; }
}
