using DesktopOrganizer.Dashboard.Services;
using DesktopOrganizer.Shared.Configuration;
using System.Collections.ObjectModel;
using System.IO;
using System.Windows.Media;

namespace DesktopOrganizer.Dashboard.ViewModels;

public sealed class MainWindowViewModel : ViewModelBase
{
    private readonly DashboardConfigService _configService;
    private readonly IShortcutIconResolver? _shortcutIconResolver;
    private GroupListItemViewModel? _selectedGroup;
    private GroupItemViewModel? _selectedItem;
    private GroupDetailsViewModel _groupDetails = GroupDetailsViewModel.Empty;
    private AppConfig? _config;
    private bool _isLoaded;
    private bool _hasPendingChanges;
    private bool _showExpandedAppNames;
    private GroupDetailsViewModel? _trackedGroupDetails;
    private bool _isLoadingGlobalSettings;

    public MainWindowViewModel(DashboardConfigService configService, IShortcutIconResolver? shortcutIconResolver = null)
    {
        _configService = configService;
        _shortcutIconResolver = shortcutIconResolver ?? new ShortcutMetadataResolver();
    }

    public string ConfigPath => _configService.ConfigPath;

    public ObservableCollection<GroupListItemViewModel> Groups { get; } = [];

    public IReadOnlyList<ExpandDirection> ExpandDirectionOptions { get; } = Enum.GetValues<ExpandDirection>();

    public IReadOnlyList<CollapseMode> CollapseModeOptions { get; } = Enum.GetValues<CollapseMode>();

    public GroupListItemViewModel? SelectedGroup
    {
        get => _selectedGroup;
        set => SelectGroup(value, commitCurrentSelection: true, preferredSelectedItemId: null);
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

    public bool HasPendingChanges
    {
        get => _hasPendingChanges;
        private set => SetProperty(ref _hasPendingChanges, value);
    }

    public bool ShowExpandedAppNames
    {
        get => _showExpandedAppNames;
        set
        {
            if (!SetProperty(ref _showExpandedAppNames, value) || _isLoadingGlobalSettings)
            {
                return;
            }

            HasPendingChanges = true;
        }
    }

    public GroupDetailsViewModel GroupDetails
    {
        get => _groupDetails;
        private set => SetProperty(ref _groupDetails, value);
    }

    public async Task LoadAsync(CancellationToken cancellationToken)
    {
        var selectedGroupId = _selectedGroup?.Id;
        var selectedItemId = _selectedItem?.Id;
        var pendingGroupDetails = CapturePendingSelectedGroupDetails();
        var pendingGlobalSettings = CapturePendingGlobalSettings();
        var hadPendingChanges = pendingGroupDetails is not null || pendingGlobalSettings is not null;

        _config = await _configService.LoadAsync(cancellationToken);
        if (pendingGroupDetails is not null)
        {
            _config = ApplyPendingGroupDetails(_config, pendingGroupDetails);
        }

        if (pendingGlobalSettings is not null)
        {
            _config = ApplyPendingGlobalSettings(_config, pendingGlobalSettings);
        }

        _isLoadingGlobalSettings = true;
        ShowExpandedAppNames = _config.GlobalSettings.ShowExpandedAppNames;
        _isLoadingGlobalSettings = false;

        _selectedGroup = null;
        GroupDetails = GroupDetailsViewModel.Empty;
        SelectedItem = null;
        OnPropertyChanged(nameof(SelectedGroup));
        OnPropertyChanged(nameof(HasSelectedGroup));

        Groups.Clear();
        foreach (var group in _config.Groups)
        {
            Groups.Add(BuildGroupListItem(group));
        }

        IsLoaded = true;
        SelectGroup(
            Groups.FirstOrDefault(group => string.Equals(group.Id, selectedGroupId, StringComparison.Ordinal))
                ?? Groups.FirstOrDefault(),
            commitCurrentSelection: false,
            preferredSelectedItemId: selectedItemId);
        HasPendingChanges = hadPendingChanges;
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

        var newListItem = BuildGroupListItem(newGroup);
        Groups.Add(newListItem);
        SelectedGroup = newListItem;
        HasPendingChanges = true;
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
            HasPendingChanges = true;
            return;
        }

        SelectedGroup = Groups[Math.Clamp(removeIndex - 1, 0, Groups.Count - 1)];
        HasPendingChanges = true;
    }

    public void UpdateGroupName(string name)
    {
        if (SelectedGroup is null)
        {
            return;
        }

        GroupDetails.Name = name;
    }

    public void UpdateExpandDirection(ExpandDirection expandDirection)
    {
        GroupDetails.ExpandDirection = expandDirection;
    }

    public void UpdateCollapseMode(CollapseMode collapseMode)
    {
        GroupDetails.CollapseMode = collapseMode;
    }

    public async Task SaveAsync(CancellationToken cancellationToken)
    {
        EnsureConfigLoaded();
        CommitSelectedGroupDetails();
        _config = _config! with
        {
            GlobalSettings = _config.GlobalSettings with
            {
                ShowExpandedAppNames = ShowExpandedAppNames,
            },
        };
        await _configService.SaveAsync(_config!, cancellationToken);
        HasPendingChanges = false;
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
            false,
            draft.Icon);

        GroupDetails.Items.Add(item);
        RefreshItemAnchors();
        SelectedItem = item;
        CommitSelectedGroupDetails();
        HasPendingChanges = true;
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
        HasPendingChanges = true;
    }

    public void MoveSelectedItemUp()
    {
        MoveSelectedItem(-1);
    }

    public void MoveSelectedItemDown()
    {
        MoveSelectedItem(1);
    }

    public void MoveItemToIndex(GroupItemViewModel item, int targetIndex)
    {
        EnsureConfigLoaded();

        var currentIndex = GroupDetails.Items.IndexOf(item);
        if (currentIndex < 0 || targetIndex < 0 || targetIndex >= GroupDetails.Items.Count)
        {
            return;
        }

        if (currentIndex == targetIndex)
        {
            return;
        }

        GroupDetails.Items.Move(currentIndex, targetIndex);
        RefreshItemAnchors();
        CommitSelectedGroupDetails();
        HasPendingChanges = true;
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
            .Select((item, index) => new GroupItemViewModel(
                item.Id,
                item.Name,
                item.TargetPath,
                item.ShortcutPath,
                item.Arguments,
                item.WorkingDirectory,
                index == 0,
                _shortcutIconResolver?.ResolveIcon(item.ShortcutPath, item.TargetPath)))
            .ToArray();

        return new GroupDetailsViewModel(group.Id, group.Name, group.ExpandDirection, group.CollapseMode, itemViewModels);
    }

    private GroupListItemViewModel BuildGroupListItem(GroupConfig group)
    {
        return new GroupListItemViewModel(
            group.Id,
            group.Name,
            group.Enabled,
            group.RuntimeState.Status.ToString(),
            ResolveAnchorIcon(group));
    }

    private ImageSource? ResolveAnchorIcon(GroupConfig group)
    {
        var anchorItem = group.Items
            .Where(item => item.Enabled)
            .OrderBy(item => item.Order)
            .ThenBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault();

        return anchorItem is null
            ? null
            : _shortcutIconResolver?.ResolveIcon(anchorItem.ShortcutPath, anchorItem.TargetPath);
    }

    private void SelectGroup(GroupListItemViewModel? value, bool commitCurrentSelection, string? preferredSelectedItemId)
    {
        if (EqualityComparer<GroupListItemViewModel?>.Default.Equals(_selectedGroup, value))
        {
            return;
        }

        if (commitCurrentSelection)
        {
            CommitSelectedGroupDetails();
        }

        _selectedGroup = value;
        OnPropertyChanged(nameof(SelectedGroup));
        OnPropertyChanged(nameof(HasSelectedGroup));
        DetachGroupDetailsTracking();
        GroupDetails = value is null ? GroupDetailsViewModel.Empty : BuildGroupDetails(value.Id);
        AttachGroupDetailsTracking(GroupDetails);

        SelectedItem = string.IsNullOrWhiteSpace(preferredSelectedItemId)
            ? GroupDetails.Items.FirstOrDefault()
            : GroupDetails.Items.FirstOrDefault(item => string.Equals(item.Id, preferredSelectedItemId, StringComparison.Ordinal))
                ?? GroupDetails.Items.FirstOrDefault();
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
        var updatedGroup = updatedGroups.First(group => string.Equals(group.Id, _selectedGroup.Id, StringComparison.Ordinal));
        _selectedGroup.AnchorIcon = ResolveAnchorIcon(updatedGroup);
    }

    private PendingGroupDetails? CapturePendingSelectedGroupDetails()
    {
        if (_config is null || _selectedGroup is null || string.IsNullOrWhiteSpace(GroupDetails.Id))
        {
            return null;
        }

        var persistedGroup = _config.Groups.FirstOrDefault(group => string.Equals(group.Id, _selectedGroup.Id, StringComparison.Ordinal));
        if (persistedGroup is null || !HasPendingSelectedGroupEdits(persistedGroup))
        {
            return null;
        }

        return new PendingGroupDetails(
            GroupDetails.Id,
            GroupDetails.Name,
            GroupDetails.ExpandDirection,
            GroupDetails.CollapseMode,
            GroupDetails.Items.Select(item => new PendingGroupItem(item.Id, item.Name, item.TargetPath, item.ShortcutPath, item.Arguments, item.WorkingDirectory)).ToArray());
    }

    private bool HasPendingSelectedGroupEdits(GroupConfig persistedGroup)
    {
        var persistedItems = persistedGroup.Items
            .OrderBy(item => item.Order)
            .ThenBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (!string.Equals(GroupDetails.Name, persistedGroup.Name, StringComparison.Ordinal)
            || GroupDetails.ExpandDirection != persistedGroup.ExpandDirection
            || GroupDetails.CollapseMode != persistedGroup.CollapseMode
            || GroupDetails.Items.Count != persistedItems.Length)
        {
            return true;
        }

        for (var index = 0; index < GroupDetails.Items.Count; index++)
        {
            var currentItem = GroupDetails.Items[index];
            var persistedItem = persistedItems[index];
            if (!string.Equals(currentItem.Id, persistedItem.Id, StringComparison.Ordinal)
                || !string.Equals(currentItem.Name, persistedItem.Name, StringComparison.Ordinal)
                || !string.Equals(currentItem.TargetPath, persistedItem.TargetPath, StringComparison.Ordinal)
                || !string.Equals(currentItem.ShortcutPath, persistedItem.ShortcutPath, StringComparison.Ordinal)
                || !string.Equals(currentItem.Arguments, persistedItem.Arguments, StringComparison.Ordinal)
                || !string.Equals(currentItem.WorkingDirectory, persistedItem.WorkingDirectory, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private PendingGlobalSettings? CapturePendingGlobalSettings()
    {
        if (_config is null || _config.GlobalSettings.ShowExpandedAppNames == ShowExpandedAppNames)
        {
            return null;
        }

        return new PendingGlobalSettings(ShowExpandedAppNames);
    }

    private static AppConfig ApplyPendingGroupDetails(AppConfig config, PendingGroupDetails pendingGroupDetails)
    {
        return config with
        {
            Groups = config.Groups
                .Select(group => !string.Equals(group.Id, pendingGroupDetails.Id, StringComparison.Ordinal)
                    ? group
                    : group with
                    {
                        Name = pendingGroupDetails.Name,
                        ExpandDirection = pendingGroupDetails.ExpandDirection,
                        CollapseMode = pendingGroupDetails.CollapseMode,
                        DesktopBinding = BuildDesktopBinding(group.DesktopBinding, pendingGroupDetails.Items),
                        Items = pendingGroupDetails.Items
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
                    })
                .ToArray(),
        };
    }

    private static AppConfig ApplyPendingGlobalSettings(AppConfig config, PendingGlobalSettings pendingGlobalSettings)
    {
        return config with
        {
            GlobalSettings = config.GlobalSettings with
            {
                ShowExpandedAppNames = pendingGlobalSettings.ShowExpandedAppNames,
            },
        };
    }

    private DesktopBinding BuildDesktopBinding(DesktopBinding currentBinding)
    {
        return BuildDesktopBinding(currentBinding, GroupDetails.Items.Select(item => new PendingGroupItem(item.Id, item.Name, item.TargetPath, item.ShortcutPath, item.Arguments, item.WorkingDirectory)));
    }

    private static DesktopBinding BuildDesktopBinding(DesktopBinding currentBinding, IEnumerable<PendingGroupItem> items)
    {
        var anchorItem = items.FirstOrDefault();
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
        HasPendingChanges = true;
    }

    private void RefreshItemAnchors()
    {
        for (var index = 0; index < GroupDetails.Items.Count; index++)
        {
            GroupDetails.Items[index].IsAnchor = index == 0;
        }
    }

    private void AttachGroupDetailsTracking(GroupDetailsViewModel groupDetails)
    {
        _trackedGroupDetails = groupDetails;
        _trackedGroupDetails.PropertyChanged += HandleGroupDetailsPropertyChanged;
    }

    private void DetachGroupDetailsTracking()
    {
        if (_trackedGroupDetails is null)
        {
            return;
        }

        _trackedGroupDetails.PropertyChanged -= HandleGroupDetailsPropertyChanged;
        _trackedGroupDetails = null;
    }

    private void HandleGroupDetailsPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (_selectedGroup is null)
        {
            return;
        }

        if (string.Equals(e.PropertyName, nameof(GroupDetailsViewModel.Name), StringComparison.Ordinal))
        {
            _selectedGroup.Name = GroupDetails.Name;
            HasPendingChanges = true;
            return;
        }

        if (string.Equals(e.PropertyName, nameof(GroupDetailsViewModel.ExpandDirection), StringComparison.Ordinal)
            || string.Equals(e.PropertyName, nameof(GroupDetailsViewModel.CollapseMode), StringComparison.Ordinal))
        {
            HasPendingChanges = true;
        }
    }

    private void EnsureConfigLoaded()
    {
        if (_config is null)
        {
            throw new InvalidOperationException("Configuration has not been loaded yet.");
        }
    }

    private sealed record PendingGroupDetails(
        string Id,
        string Name,
        ExpandDirection ExpandDirection,
        CollapseMode CollapseMode,
        IReadOnlyList<PendingGroupItem> Items);

    private sealed record PendingGlobalSettings(bool ShowExpandedAppNames);

    private sealed record PendingGroupItem(
        string Id,
        string Name,
        string TargetPath,
        string? ShortcutPath,
        string Arguments,
        string? WorkingDirectory);
}
