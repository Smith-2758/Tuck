using DesktopOrganizer.Shared.Configuration;
using System.Collections.ObjectModel;

namespace DesktopOrganizer.Dashboard.ViewModels;

public sealed class GroupDetailsViewModel : ViewModelBase
{
    private string _name;
    private ExpandDirection _expandDirection;
    private CollapseMode _collapseMode;

    public GroupDetailsViewModel(string id, string name, ExpandDirection expandDirection, CollapseMode collapseMode, IEnumerable<GroupItemViewModel> items)
    {
        Id = id;
        _name = name;
        _expandDirection = expandDirection;
        _collapseMode = collapseMode;
        Items = new ObservableCollection<GroupItemViewModel>(items);
    }

    public string Id { get; }

    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    public ExpandDirection ExpandDirection
    {
        get => _expandDirection;
        set => SetProperty(ref _expandDirection, value);
    }

    public CollapseMode CollapseMode
    {
        get => _collapseMode;
        set => SetProperty(ref _collapseMode, value);
    }

    public ObservableCollection<GroupItemViewModel> Items { get; }

    public static GroupDetailsViewModel Empty { get; } = new(
        string.Empty,
        "未选择分组",
        ExpandDirection.Right,
        CollapseMode.AutoOnLeaveOrBlankClick,
        Array.Empty<GroupItemViewModel>());
}
