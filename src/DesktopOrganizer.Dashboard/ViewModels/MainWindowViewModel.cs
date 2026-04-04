using DesktopOrganizer.Dashboard.Services;
using DesktopOrganizer.Shared.Configuration;
using System.Collections.ObjectModel;

namespace DesktopOrganizer.Dashboard.ViewModels;

public sealed class MainWindowViewModel : ViewModelBase
{
    private readonly DashboardConfigService _configService;
    private GroupListItemViewModel? _selectedGroup;
    private GroupDetailsViewModel _groupDetails = GroupDetailsViewModel.Empty;
    private AppConfig? _config;
    private bool _isLoaded;

    public MainWindowViewModel(DashboardConfigService configService)
    {
        _configService = configService;
    }

    public string ConfigPath => _configService.ConfigPath;

    public ObservableCollection<GroupListItemViewModel> Groups { get; } = [];

    public IReadOnlyList<ExpandDirection> ExpandDirectionOptions { get; } = Enum.GetValues<ExpandDirection>();

    public IReadOnlyList<CollapseMode> CollapseModeOptions { get; } = Enum.GetValues<CollapseMode>();

    public GroupListItemViewModel? SelectedGroup
    {
        get => _selectedGroup;
        set
        {
            if (EqualityComparer<GroupListItemViewModel?>.Default.Equals(_selectedGroup, value))
            {
                return;
            }

            CommitSelectedGroupDetails();
            _selectedGroup = value;
            OnPropertyChanged();
            GroupDetails = value is null ? GroupDetailsViewModel.Empty : BuildGroupDetails(value.Id);
        }
    }

    public bool IsLoaded
    {
        get => _isLoaded;
        private set => SetProperty(ref _isLoaded, value);
    }

    public GroupDetailsViewModel GroupDetails
    {
        get => _groupDetails;
        private set => SetProperty(ref _groupDetails, value);
    }

    public async Task LoadAsync(CancellationToken cancellationToken)
    {
        _config = await _configService.LoadAsync(cancellationToken);

        Groups.Clear();
        foreach (var group in _config.Groups)
        {
            Groups.Add(new GroupListItemViewModel(group.Id, group.Name, group.Enabled, group.RuntimeState.Status.ToString()));
        }

        IsLoaded = true;
        SelectedGroup = Groups.FirstOrDefault();
    }

    public void CreateGroup()
    {
        EnsureConfigLoaded();
        CommitSelectedGroupDetails();

        var newGroupId = $"grp-{Guid.NewGuid():N}";

        var newGroup = new GroupConfig(
            newGroupId[..12],
            "New Group",
            true,
            _config!.GlobalSettings.ExpandDirectionDefault,
            _config.GlobalSettings.CollapseModeDefault,
            new AnchorPolicy(AnchorSource.FirstItem, true, true),
            new DesktopBinding(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), null, null, null),
            Array.Empty<ItemConfig>(),
            new RuntimeState(GroupHealthStatus.Healthy, null, null, null, null, null, false, null));

        _config = _config with
        {
            Groups = _config.Groups.Concat([newGroup]).ToArray(),
        };

        var newListItem = new GroupListItemViewModel(newGroup.Id, newGroup.Name, newGroup.Enabled, newGroup.RuntimeState.Status.ToString());
        Groups.Add(newListItem);
        SelectedGroup = newListItem;
    }

    public void DeleteSelectedGroup()
    {
        EnsureConfigLoaded();

        if (SelectedGroup is null)
        {
            return;
        }

        var selectedGroup = SelectedGroup;
        var removeIndex = Groups.IndexOf(selectedGroup);
        _selectedGroup = null;
        OnPropertyChanged(nameof(SelectedGroup));

        var remainingGroups = _config!.Groups.Where(group => group.Id != selectedGroup.Id).ToArray();
        _config = _config with { Groups = remainingGroups };
        Groups.Remove(selectedGroup);

        if (Groups.Count == 0)
        {
            GroupDetails = GroupDetailsViewModel.Empty;
            return;
        }

        SelectedGroup = Groups[Math.Clamp(removeIndex - 1, 0, Groups.Count - 1)];
    }

    public void UpdateGroupName(string name)
    {
        if (SelectedGroup is null)
        {
            return;
        }

        GroupDetails.Name = name;
        SelectedGroup.Name = name;
        CommitSelectedGroupDetails();
    }

    public void UpdateExpandDirection(ExpandDirection expandDirection)
    {
        GroupDetails.ExpandDirection = expandDirection;
        CommitSelectedGroupDetails();
    }

    public void UpdateCollapseMode(CollapseMode collapseMode)
    {
        GroupDetails.CollapseMode = collapseMode;
        CommitSelectedGroupDetails();
    }

    public async Task SaveAsync(CancellationToken cancellationToken)
    {
        EnsureConfigLoaded();
        CommitSelectedGroupDetails();
        await _configService.SaveAsync(_config!, cancellationToken);
    }

    private GroupDetailsViewModel BuildGroupDetails(string groupId)
    {
        var group = _config?.Groups.FirstOrDefault(candidate => candidate.Id == groupId);
        if (group is null)
        {
            return GroupDetailsViewModel.Empty;
        }

        var orderedItems = group.Items
            .OrderBy(item => item.Order)
            .ThenBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var itemViewModels = orderedItems
            .Select((item, index) => new GroupItemViewModel(item.Name, item.TargetPath, item.ShortcutPath, index == 0))
            .ToArray();

        return new GroupDetailsViewModel(group.Id, group.Name, group.ExpandDirection, group.CollapseMode, itemViewModels);
    }

    private void CommitSelectedGroupDetails()
    {
        if (_config is null || _selectedGroup is null || string.IsNullOrWhiteSpace(GroupDetails.Id))
        {
            return;
        }

        var updatedGroups = _config.Groups
            .Select(group => group.Id == _selectedGroup.Id
                ? group with
                {
                    Name = GroupDetails.Name,
                    ExpandDirection = GroupDetails.ExpandDirection,
                    CollapseMode = GroupDetails.CollapseMode,
                }
                : group)
            .ToArray();

        _config = _config with { Groups = updatedGroups };
        _selectedGroup.Name = GroupDetails.Name;
    }

    private void EnsureConfigLoaded()
    {
        if (_config is null)
        {
            throw new InvalidOperationException("Configuration has not been loaded yet.");
        }
    }
}
