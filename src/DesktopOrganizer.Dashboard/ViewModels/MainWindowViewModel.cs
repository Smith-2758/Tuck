using DesktopOrganizer.Dashboard.Services;
using DesktopOrganizer.Shared.Configuration;
using System.Collections.ObjectModel;
using System.IO;

namespace DesktopOrganizer.Dashboard.ViewModels;

public sealed class MainWindowViewModel : ViewModelBase
{
    private readonly DashboardConfigService _configService;
    private GroupListItemViewModel? _selectedGroup;
    private GroupItemViewModel? _selectedItem;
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
            OnPropertyChanged(nameof(HasSelectedGroup));
            GroupDetails = value is null ? GroupDetailsViewModel.Empty : BuildGroupDetails(value.Id);
            SelectedItem = GroupDetails.Items.FirstOrDefault();
        }
    }

    public bool HasSelectedGroup => SelectedGroup is not null;

    public GroupItemViewModel? SelectedItem
    {
        get => _selectedItem;
        set
        {
            if (SetProperty(ref _selectedItem, value))
            {
                OnPropertyChanged(nameof(HasSelectedItem));
            }
        }
    }

    public bool HasSelectedItem => SelectedItem is not null;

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

    public void AddItem(ShortcutItemDraft draft)
    {
        EnsureConfigLoaded();

        if (SelectedGroup is null)
        {
            return;
        }

        var item = new GroupItemViewModel(
            $"item-{Guid.NewGuid():N}"[..13],
            draft.Name,
            draft.TargetPath,
            draft.ShortcutPath,
            draft.Arguments,
            draft.WorkingDirectory,
            false);

        GroupDetails.Items.Add(item);
        RefreshItemAnchors();
        SelectedItem = item;
        CommitSelectedGroupDetails();
    }

    public void RemoveSelectedItem()
    {
        EnsureConfigLoaded();

        if (SelectedItem is null)
        {
            return;
        }

        var removeIndex = GroupDetails.Items.IndexOf(SelectedItem);
        if (removeIndex < 0)
        {
            return;
        }

        GroupDetails.Items.RemoveAt(removeIndex);
        RefreshItemAnchors();
        SelectedItem = GroupDetails.Items.Count == 0
            ? null
            : GroupDetails.Items[Math.Clamp(removeIndex - 1, 0, GroupDetails.Items.Count - 1)];
        CommitSelectedGroupDetails();
    }

    public void MoveSelectedItemUp()
    {
        MoveSelectedItem(-1);
    }

    public void MoveSelectedItemDown()
    {
        MoveSelectedItem(1);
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
            .Select((item, index) => new GroupItemViewModel(item.Id, item.Name, item.TargetPath, item.ShortcutPath, item.Arguments, item.WorkingDirectory, index == 0))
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
                    DesktopBinding = BuildDesktopBinding(group.DesktopBinding),
                    Items = GroupDetails.Items
                        .Select((item, index) => new ItemConfig(
                            item.Id,
                            item.Name,
                            ItemType.Shortcut,
                            item.ShortcutPath,
                            item.TargetPath,
                            item.Arguments,
                            item.WorkingDirectory,
                            IconSource.Shortcut,
                            true,
                            index))
                        .ToArray(),
                }
                : group)
            .ToArray();

        _config = _config with { Groups = updatedGroups };
        _selectedGroup.Name = GroupDetails.Name;
    }

    private DesktopBinding BuildDesktopBinding(DesktopBinding currentBinding)
    {
        var anchorItem = GroupDetails.Items.FirstOrDefault();
        if (anchorItem is null)
        {
            return currentBinding with
            {
                ManagedAnchorShortcutPath = null,
                LastKnownAnchorShortcutName = null,
                LastKnownAnchorTargetPath = null,
            };
        }

        return currentBinding with
        {
            ManagedAnchorShortcutPath = anchorItem.ShortcutPath,
            LastKnownAnchorShortcutName = string.IsNullOrWhiteSpace(anchorItem.ShortcutPath)
                ? null
                : Path.GetFileName(anchorItem.ShortcutPath),
            LastKnownAnchorTargetPath = anchorItem.TargetPath,
        };
    }

    private void MoveSelectedItem(int delta)
    {
        EnsureConfigLoaded();

        if (SelectedItem is null)
        {
            return;
        }

        var currentIndex = GroupDetails.Items.IndexOf(SelectedItem);
        if (currentIndex < 0)
        {
            return;
        }

        var targetIndex = currentIndex + delta;
        if (targetIndex < 0 || targetIndex >= GroupDetails.Items.Count)
        {
            return;
        }

        GroupDetails.Items.Move(currentIndex, targetIndex);
        RefreshItemAnchors();
        CommitSelectedGroupDetails();
    }

    private void RefreshItemAnchors()
    {
        for (var index = 0; index < GroupDetails.Items.Count; index++)
        {
            GroupDetails.Items[index].IsAnchor = index == 0;
        }
    }

    private void EnsureConfigLoaded()
    {
        if (_config is null)
        {
            throw new InvalidOperationException("Configuration has not been loaded yet.");
        }
    }
}
