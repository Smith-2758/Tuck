using DesktopOrganizer.Shared.Configuration;
using DesktopOrganizer.Dashboard.Services;
using DesktopOrganizer.Dashboard.ViewModels;
using System.Windows.Media;

namespace DesktopOrganizer.Dashboard.Tests.ViewModels;

public sealed class MainWindowViewModelTests : IDisposable
{
    private readonly string _tempDirectory;
    private readonly string _configPath;

    public MainWindowViewModelTests()
    {
        _tempDirectory = Path.Combine(Path.GetTempPath(), "desktop-organizer-dashboard-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDirectory);
        _configPath = Path.Combine(_tempDirectory, "desktop-organizer.json");
    }

    [Fact]
    public async Task LoadAsync_populates_groups_and_selects_first_group()
    {
        var configStore = new ConfigStore(_configPath);
        await configStore.SaveAsync(CreateConfig(), CancellationToken.None);

        var service = new DashboardConfigService(_configPath);
        var viewModel = new MainWindowViewModel(service);

        await viewModel.LoadAsync(CancellationToken.None);

        Assert.Equal("Office", viewModel.Groups[0].Name);
        Assert.Equal(viewModel.Groups[0], viewModel.SelectedGroup);
        Assert.Equal("Office", viewModel.GroupDetails.Name);
    }

    [Fact]
    public async Task LoadAsync_marks_first_sorted_item_as_current_anchor_and_maps_group_settings()
    {
        var configStore = new ConfigStore(_configPath);
        await configStore.SaveAsync(CreateConfig(), CancellationToken.None);

        var service = new DashboardConfigService(_configPath);
        var viewModel = new MainWindowViewModel(service);

        await viewModel.LoadAsync(CancellationToken.None);

        Assert.Equal(ExpandDirection.Left, viewModel.GroupDetails.ExpandDirection);
        Assert.Equal(CollapseMode.ManualByWheel, viewModel.GroupDetails.CollapseMode);
        Assert.Equal("Excel", viewModel.GroupDetails.Items[0].Name);
        Assert.True(viewModel.GroupDetails.Items[0].IsAnchor);
        Assert.False(viewModel.GroupDetails.Items[1].IsAnchor);
    }

    [Fact]
    public async Task SelectedGroup_updates_group_details_when_user_switches_groups()
    {
        var configStore = new ConfigStore(_configPath);
        await configStore.SaveAsync(CreateConfigWithTwoGroups(), CancellationToken.None);

        var service = new DashboardConfigService(_configPath);
        var viewModel = new MainWindowViewModel(service);

        await viewModel.LoadAsync(CancellationToken.None);
        viewModel.SelectedGroup = viewModel.Groups[1];

        Assert.Equal("Creative", viewModel.GroupDetails.Name);
        Assert.Equal(ExpandDirection.Center, viewModel.GroupDetails.ExpandDirection);
        Assert.Equal("Figma", viewModel.GroupDetails.Items[0].Name);
        Assert.True(viewModel.GroupDetails.Items[0].IsAnchor);
    }

    [Fact]
    public async Task CreateGroup_adds_new_group_using_global_defaults_and_selects_it()
    {
        var configStore = new ConfigStore(_configPath);
        await configStore.SaveAsync(CreateConfig(), CancellationToken.None);

        var service = new DashboardConfigService(_configPath);
        var viewModel = new MainWindowViewModel(service);

        await viewModel.LoadAsync(CancellationToken.None);
        viewModel.CreateGroup();

        Assert.Equal(2, viewModel.Groups.Count);
        Assert.Equal(viewModel.Groups[^1], viewModel.SelectedGroup);
        Assert.Equal("New Group", viewModel.GroupDetails.Name);
        Assert.Equal(ExpandDirection.Right, viewModel.GroupDetails.ExpandDirection);
        Assert.Equal(CollapseMode.AutoOnLeaveOrBlankClick, viewModel.GroupDetails.CollapseMode);
    }

    [Fact]
    public async Task DeleteSelectedGroup_removes_current_group_and_selects_remaining_group()
    {
        var configStore = new ConfigStore(_configPath);
        await configStore.SaveAsync(CreateConfigWithTwoGroups(), CancellationToken.None);

        var service = new DashboardConfigService(_configPath);
        var viewModel = new MainWindowViewModel(service);

        await viewModel.LoadAsync(CancellationToken.None);
        viewModel.SelectedGroup = viewModel.Groups[1];
        viewModel.DeleteSelectedGroup();

        Assert.Single(viewModel.Groups);
        Assert.Equal("Office", viewModel.SelectedGroup?.Name);
        Assert.Equal("Office", viewModel.GroupDetails.Name);
    }

    [Fact]
    public async Task SaveAsync_persists_group_detail_changes_to_json()
    {
        var configStore = new ConfigStore(_configPath);
        await configStore.SaveAsync(CreateConfig(), CancellationToken.None);

        var service = new DashboardConfigService(_configPath);
        var viewModel = new MainWindowViewModel(service);

        await viewModel.LoadAsync(CancellationToken.None);
        viewModel.UpdateGroupName("Office Tools");
        viewModel.UpdateExpandDirection(ExpandDirection.Center);
        viewModel.UpdateCollapseMode(CollapseMode.ManualByWheel);

        await viewModel.SaveAsync(CancellationToken.None);

        var reloaded = await new ConfigStore(_configPath).LoadAsync(CancellationToken.None);
        Assert.Equal("Office Tools", reloaded.Groups[0].Name);
        Assert.Equal(ExpandDirection.Center, reloaded.Groups[0].ExpandDirection);
        Assert.Equal(CollapseMode.ManualByWheel, reloaded.Groups[0].CollapseMode);
    }

    [Fact]
    public async Task Editing_group_details_directly_marks_view_model_as_having_pending_changes()
    {
        var configStore = new ConfigStore(_configPath);
        await configStore.SaveAsync(CreateConfig(), CancellationToken.None);

        var service = new DashboardConfigService(_configPath);
        var viewModel = new MainWindowViewModel(service);

        await viewModel.LoadAsync(CancellationToken.None);
        viewModel.GroupDetails.Name = "Office Draft";

        Assert.True(viewModel.HasPendingChanges);
    }

    [Fact]
    public async Task LoadAsync_reads_show_expanded_app_names_setting()
    {
        var configStore = new ConfigStore(_configPath);
        await configStore.SaveAsync(CreateConfig() with
        {
            GlobalSettings = CreateConfig().GlobalSettings with { ShowExpandedAppNames = true }
        }, CancellationToken.None);

        var service = new DashboardConfigService(_configPath);
        var viewModel = new MainWindowViewModel(service);

        await viewModel.LoadAsync(CancellationToken.None);

        Assert.True(viewModel.ShowExpandedAppNames);
    }

    [Fact]
    public async Task SaveAsync_persists_show_expanded_app_names_setting()
    {
        var configStore = new ConfigStore(_configPath);
        await configStore.SaveAsync(CreateConfig(), CancellationToken.None);

        var service = new DashboardConfigService(_configPath);
        var viewModel = new MainWindowViewModel(service);

        await viewModel.LoadAsync(CancellationToken.None);
        viewModel.ShowExpandedAppNames = true;
        await viewModel.SaveAsync(CancellationToken.None);

        var reloaded = await new ConfigStore(_configPath).LoadAsync(CancellationToken.None);
        Assert.True(reloaded.GlobalSettings.ShowExpandedAppNames);
    }

    [Fact]
    public async Task LoadAsync_preserves_pending_show_expanded_app_names_change_after_external_reload()
    {
        var configStore = new ConfigStore(_configPath);
        await configStore.SaveAsync(CreateConfig(), CancellationToken.None);

        var service = new DashboardConfigService(_configPath);
        var viewModel = new MainWindowViewModel(service);

        await viewModel.LoadAsync(CancellationToken.None);
        viewModel.ShowExpandedAppNames = true;

        await configStore.SaveAsync(CreateConfig() with
        {
            Groups = CreateConfig().Groups.Select(group => group.Id == "grp-office" ? group with { Name = "Office Reloaded" } : group).ToArray()
        }, CancellationToken.None);

        await viewModel.LoadAsync(CancellationToken.None);

        Assert.True(viewModel.ShowExpandedAppNames);
        Assert.True(viewModel.HasPendingChanges);
        Assert.Equal("Office Reloaded", viewModel.GroupDetails.Name);
    }

    [Fact]
    public async Task SaveAsync_preserves_pending_edits_after_switching_selected_group()
    {
        var configStore = new ConfigStore(_configPath);
        await configStore.SaveAsync(CreateConfigWithTwoGroups(), CancellationToken.None);

        var service = new DashboardConfigService(_configPath);
        var viewModel = new MainWindowViewModel(service);

        await viewModel.LoadAsync(CancellationToken.None);
        viewModel.GroupDetails.Name = "Office Reloaded";
        viewModel.GroupDetails.ExpandDirection = ExpandDirection.Center;
        viewModel.SelectedGroup = viewModel.Groups[1];

        await viewModel.SaveAsync(CancellationToken.None);

        var reloaded = await new ConfigStore(_configPath).LoadAsync(CancellationToken.None);
        var updatedOfficeGroup = Assert.Single(reloaded.Groups.Where(group => group.Id == "grp-office"));
        Assert.Equal("Office Reloaded", updatedOfficeGroup.Name);
        Assert.Equal(ExpandDirection.Center, updatedOfficeGroup.ExpandDirection);
    }

    [Fact]
    public async Task SaveAsync_persists_new_group_to_json()
    {
        var configStore = new ConfigStore(_configPath);
        await configStore.SaveAsync(CreateConfig(), CancellationToken.None);

        var service = new DashboardConfigService(_configPath);
        var viewModel = new MainWindowViewModel(service);

        await viewModel.LoadAsync(CancellationToken.None);
        viewModel.CreateGroup();
        await viewModel.SaveAsync(CancellationToken.None);

        var reloaded = await new ConfigStore(_configPath).LoadAsync(CancellationToken.None);
        Assert.Equal(2, reloaded.Groups.Count);
        Assert.Contains(reloaded.Groups, group => group.Name == "New Group");
    }

    [Fact]
    public async Task SaveAsync_persists_group_deletion_to_json()
    {
        var configStore = new ConfigStore(_configPath);
        await configStore.SaveAsync(CreateConfigWithTwoGroups(), CancellationToken.None);

        var service = new DashboardConfigService(_configPath);
        var viewModel = new MainWindowViewModel(service);

        await viewModel.LoadAsync(CancellationToken.None);
        viewModel.SelectedGroup = viewModel.Groups[1];
        viewModel.DeleteSelectedGroup();
        await viewModel.SaveAsync(CancellationToken.None);

        var reloaded = await new ConfigStore(_configPath).LoadAsync(CancellationToken.None);
        Assert.Single(reloaded.Groups);
        Assert.Equal("Office", reloaded.Groups[0].Name);
    }

    [Fact]
    public async Task LoadAsync_preserves_selected_group_when_reloading_after_external_config_change()
    {
        var configStore = new ConfigStore(_configPath);
        await configStore.SaveAsync(CreateConfigWithTwoGroups(), CancellationToken.None);

        var viewModel = new MainWindowViewModel(new DashboardConfigService(_configPath));
        await viewModel.LoadAsync(CancellationToken.None);
        viewModel.SelectedGroup = viewModel.Groups[1];

        await configStore.SaveAsync(CreateRenamedConfigWithTwoGroups(), CancellationToken.None);
        await viewModel.LoadAsync(CancellationToken.None);

        Assert.Equal("Creative Reloaded", viewModel.SelectedGroup?.Name);
        Assert.Equal("Creative Reloaded", viewModel.GroupDetails.Name);
    }

    [Fact]
    public async Task LoadAsync_preserves_unsaved_selected_group_edits_when_external_group_is_added()
    {
        var configStore = new ConfigStore(_configPath);
        await configStore.SaveAsync(CreateConfigWithTwoGroups(), CancellationToken.None);

        var viewModel = new MainWindowViewModel(new DashboardConfigService(_configPath));
        await viewModel.LoadAsync(CancellationToken.None);
        viewModel.GroupDetails.Name = "Office Draft";

        await configStore.SaveAsync(CreateConfigWithThreeGroups(), CancellationToken.None);
        await viewModel.LoadAsync(CancellationToken.None);

        Assert.Equal("Office Draft", viewModel.GroupDetails.Name);
        Assert.Equal(3, viewModel.Groups.Count);
        Assert.Contains(viewModel.Groups, group => group.Name == "Browser");
    }

    [Fact]
    public async Task LoadAsync_populates_icons_for_items_loaded_from_config()
    {
        var configStore = new ConfigStore(_configPath);
        await configStore.SaveAsync(CreateConfig(), CancellationToken.None);

        var viewModel = new MainWindowViewModel(
            new DashboardConfigService(_configPath),
            new FakeShortcutIconResolver(new DrawingImage()));

        await viewModel.LoadAsync(CancellationToken.None);

        Assert.All(viewModel.GroupDetails.Items, item => Assert.NotNull(item.Icon));
    }

    [Fact]
    public async Task LoadAsync_populates_icons_for_items_loaded_from_config_with_default_resolver_path()
    {
        var configStore = new ConfigStore(_configPath);
        await configStore.SaveAsync(CreateConfigWithRealExecutablePaths(), CancellationToken.None);

        var viewModel = new MainWindowViewModel(new DashboardConfigService(_configPath));

        await viewModel.LoadAsync(CancellationToken.None);

        Assert.All(viewModel.GroupDetails.Items, item => Assert.NotNull(item.Icon));
    }

    [Fact]
    public async Task LoadAsync_populates_anchor_icon_for_group_list_items()
    {
        var configStore = new ConfigStore(_configPath);
        await configStore.SaveAsync(CreateConfigWithTwoGroups(), CancellationToken.None);

        var anchorIcon = new DrawingImage();
        var viewModel = new MainWindowViewModel(
            new DashboardConfigService(_configPath),
            new FakeShortcutIconResolver(anchorIcon));

        await viewModel.LoadAsync(CancellationToken.None);

        var anchorIconProperty = typeof(GroupListItemViewModel).GetProperty("AnchorIcon");
        Assert.NotNull(anchorIconProperty);
        Assert.All(viewModel.Groups, group => Assert.Same(anchorIcon, anchorIconProperty!.GetValue(group)));
    }

    [Fact]
    public async Task AddItem_appends_shortcut_and_keeps_first_item_as_anchor()
    {
        var configStore = new ConfigStore(_configPath);
        await configStore.SaveAsync(CreateConfig(), CancellationToken.None);

        var viewModel = new MainWindowViewModel(new DashboardConfigService(_configPath));
        await viewModel.LoadAsync(CancellationToken.None);

        viewModel.AddItem(new ShortcutItemDraft(
            "PowerPoint",
            @"C:\Users\Test\Desktop\PowerPoint.lnk",
            @"C:\Program Files\PowerPoint\powerpnt.exe",
            string.Empty,
            @"C:\Program Files\PowerPoint",
            null));

        Assert.Equal(3, viewModel.GroupDetails.Items.Count);
        Assert.Equal("Excel", viewModel.GroupDetails.Items[0].Name);
        Assert.True(viewModel.GroupDetails.Items[0].IsAnchor);
        Assert.Equal("PowerPoint", viewModel.GroupDetails.Items[2].Name);
        Assert.False(viewModel.GroupDetails.Items[2].IsAnchor);
    }

    [Fact]
    public async Task MoveSelectedItemUp_promotes_item_to_anchor_position()
    {
        var configStore = new ConfigStore(_configPath);
        await configStore.SaveAsync(CreateConfig(), CancellationToken.None);

        var viewModel = new MainWindowViewModel(new DashboardConfigService(_configPath));
        await viewModel.LoadAsync(CancellationToken.None);

        viewModel.SelectedItem = viewModel.GroupDetails.Items[1];
        viewModel.MoveSelectedItemUp();

        Assert.Equal("Word", viewModel.GroupDetails.Items[0].Name);
        Assert.True(viewModel.GroupDetails.Items[0].IsAnchor);
        Assert.Equal("Excel", viewModel.GroupDetails.Items[1].Name);
        Assert.False(viewModel.GroupDetails.Items[1].IsAnchor);
    }

    [Fact]
    public async Task MoveItemToIndex_moves_dragged_item_to_first_position_and_marks_it_as_anchor()
    {
        var configStore = new ConfigStore(_configPath);
        await configStore.SaveAsync(CreateConfig(), CancellationToken.None);

        var viewModel = new MainWindowViewModel(new DashboardConfigService(_configPath));
        await viewModel.LoadAsync(CancellationToken.None);

        var draggedItem = viewModel.GroupDetails.Items[1];
        viewModel.MoveItemToIndex(draggedItem, 0);

        Assert.Equal("Word", viewModel.GroupDetails.Items[0].Name);
        Assert.True(viewModel.GroupDetails.Items[0].IsAnchor);
        Assert.Equal("Excel", viewModel.GroupDetails.Items[1].Name);
        Assert.False(viewModel.GroupDetails.Items[1].IsAnchor);
    }

    [Fact]
    public async Task RemoveSelectedItem_deletes_item_and_recomputes_anchor_before_save()
    {
        var configStore = new ConfigStore(_configPath);
        await configStore.SaveAsync(CreateConfig(), CancellationToken.None);

        var viewModel = new MainWindowViewModel(new DashboardConfigService(_configPath));
        await viewModel.LoadAsync(CancellationToken.None);

        viewModel.SelectedItem = viewModel.GroupDetails.Items[0];
        viewModel.RemoveSelectedItem();

        Assert.Single(viewModel.GroupDetails.Items);
        Assert.Equal("Word", viewModel.GroupDetails.Items[0].Name);
        Assert.True(viewModel.GroupDetails.Items[0].IsAnchor);
    }

    [Fact]
    public async Task SaveAsync_persists_item_add_reorder_and_remove_changes_to_json()
    {
        var configStore = new ConfigStore(_configPath);
        await configStore.SaveAsync(CreateConfig(), CancellationToken.None);

        var viewModel = new MainWindowViewModel(new DashboardConfigService(_configPath));
        await viewModel.LoadAsync(CancellationToken.None);

        viewModel.AddItem(new ShortcutItemDraft(
            "PowerPoint",
            @"C:\Users\Test\Desktop\PowerPoint.lnk",
            @"C:\Program Files\PowerPoint\powerpnt.exe",
            string.Empty,
            @"C:\Program Files\PowerPoint",
            null));
        viewModel.SelectedItem = viewModel.GroupDetails.Items[2];
        viewModel.MoveSelectedItemUp();
        viewModel.MoveSelectedItemUp();
        viewModel.SelectedItem = viewModel.GroupDetails.Items[1];
        viewModel.RemoveSelectedItem();

        await viewModel.SaveAsync(CancellationToken.None);

        var reloaded = await new ConfigStore(_configPath).LoadAsync(CancellationToken.None);
        Assert.Equal(2, reloaded.Groups[0].Items.Count);
        Assert.Equal("PowerPoint", reloaded.Groups[0].Items.OrderBy(item => item.Order).First().Name);
        Assert.DoesNotContain(reloaded.Groups[0].Items, item => item.Name == "Excel");
        Assert.Equal(@"C:\Users\Test\Desktop\PowerPoint.lnk", reloaded.Groups[0].DesktopBinding.ManagedAnchorShortcutPath);
        Assert.Equal("PowerPoint.lnk", reloaded.Groups[0].DesktopBinding.LastKnownAnchorShortcutName);
        Assert.Equal(@"C:\Program Files\PowerPoint\powerpnt.exe", reloaded.Groups[0].DesktopBinding.LastKnownAnchorTargetPath);
    }

    [Fact]
    public async Task SaveAsync_preserves_group_order_when_saving_non_first_group()
    {
        var configStore = new ConfigStore(_configPath);
        await configStore.SaveAsync(CreateConfigWithTwoGroups(), CancellationToken.None);

        var viewModel = new MainWindowViewModel(new DashboardConfigService(_configPath));
        await viewModel.LoadAsync(CancellationToken.None);
        viewModel.SelectedGroup = viewModel.Groups[1];

        await viewModel.SaveAsync(CancellationToken.None);

        var reloaded = await new ConfigStore(_configPath).LoadAsync(CancellationToken.None);
        Assert.Equal("grp-office", reloaded.Groups[0].Id);
        Assert.Equal("grp-creative", reloaded.Groups[1].Id);
        Assert.Equal("Figma.lnk", reloaded.Groups[1].DesktopBinding.LastKnownAnchorShortcutName);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDirectory))
        {
            Directory.Delete(_tempDirectory, recursive: true);
        }
    }

    private static AppConfig CreateConfig()
    {
        return new AppConfig(
            "1.0.0",
            "1.0.0",
            new GlobalSettings(true, true, 180, 24, LogLevel.Info, CollapseMode.AutoOnLeaveOrBlankClick, ExpandDirection.Right, false),
            [
                new GroupConfig(
                    "grp-office",
                    "Office",
                    true,
                    ExpandDirection.Left,
                    CollapseMode.ManualByWheel,
                    new AnchorPolicy(AnchorSource.FirstItem, true, true),
                    new DesktopBinding(@"C:\Users\Test\Desktop", @"C:\Users\Test\Desktop\Excel.lnk", "Excel.lnk", @"C:\Program Files\Excel\excel.exe"),
                    [
                        new ItemConfig("item-word", "Word", ItemType.Shortcut, @"C:\Users\Test\Desktop\Word.lnk", @"C:\Program Files\Word\word.exe", string.Empty, @"C:\Program Files\Word", IconSource.Shortcut, true, 1),
                        new ItemConfig("item-excel", "Excel", ItemType.Shortcut, @"C:\Users\Test\Desktop\Excel.lnk", @"C:\Program Files\Excel\excel.exe", string.Empty, @"C:\Program Files\Excel", IconSource.Shortcut, true, 0),
                    ],
                    new RuntimeState(GroupHealthStatus.Healthy, null, null, null, null, null, false, null))
            ]);
    }

    private static AppConfig CreateConfigWithTwoGroups()
    {
        return CreateConfig() with
        {
            Groups =
            [
                CreateConfig().Groups[0],
                new GroupConfig(
                    "grp-creative",
                    "Creative",
                    true,
                    ExpandDirection.Center,
                    CollapseMode.AutoOnLeaveOrBlankClick,
                    new AnchorPolicy(AnchorSource.FirstItem, true, true),
                    new DesktopBinding(@"C:\Users\Test\Desktop", @"C:\Users\Test\Desktop\Figma.lnk", "Figma.lnk", @"C:\Program Files\Figma\figma.exe"),
                    [
                        new ItemConfig("item-figma", "Figma", ItemType.Shortcut, @"C:\Users\Test\Desktop\Figma.lnk", @"C:\Program Files\Figma\figma.exe", string.Empty, @"C:\Program Files\Figma", IconSource.Shortcut, true, 0),
                        new ItemConfig("item-photoshop", "Photoshop", ItemType.Shortcut, @"C:\Users\Test\Desktop\Photoshop.lnk", @"C:\Program Files\Adobe\Photoshop.exe", string.Empty, @"C:\Program Files\Adobe", IconSource.Shortcut, true, 1),
                    ],
                    new RuntimeState(GroupHealthStatus.Warning, null, null, null, null, null, false, null))
            ]
        };
    }

    private static AppConfig CreateRenamedConfigWithTwoGroups()
    {
        return CreateConfigWithTwoGroups() with
        {
            Groups =
            [
                CreateConfigWithTwoGroups().Groups[0],
                CreateConfigWithTwoGroups().Groups[1] with { Name = "Creative Reloaded" }
            ]
        };
    }

    private static AppConfig CreateConfigWithThreeGroups()
    {
        return CreateConfigWithTwoGroups() with
        {
            Groups =
            [
                CreateConfigWithTwoGroups().Groups[0],
                CreateConfigWithTwoGroups().Groups[1],
                new GroupConfig(
                    "grp-browser",
                    "Browser",
                    true,
                    ExpandDirection.Right,
                    CollapseMode.AutoOnLeaveOrBlankClick,
                    new AnchorPolicy(AnchorSource.FirstItem, true, true),
                    new DesktopBinding(@"C:\Users\Test\Desktop", @"C:\Users\Test\Desktop\Chrome.lnk", "Chrome.lnk", @"C:\Program Files\Google\Chrome\chrome.exe"),
                    [
                        new ItemConfig("item-chrome", "Chrome", ItemType.Shortcut, @"C:\Users\Test\Desktop\Chrome.lnk", @"C:\Program Files\Google\Chrome\chrome.exe", string.Empty, @"C:\Program Files\Google\Chrome", IconSource.Shortcut, true, 0)
                    ],
                    new RuntimeState(GroupHealthStatus.Healthy, null, null, null, null, null, false, null))
            ]
        };
    }

    private static AppConfig CreateConfigWithRealExecutablePaths()
    {
        var notepadPath = Path.Combine(Environment.SystemDirectory, "notepad.exe");
        var writePath = Path.Combine(Environment.SystemDirectory, "write.exe");
        var secondaryPath = File.Exists(writePath) ? writePath : notepadPath;

        return new AppConfig(
            "1.0.0",
            "1.0.0",
            new GlobalSettings(true, true, 180, 24, LogLevel.Info, CollapseMode.AutoOnLeaveOrBlankClick, ExpandDirection.Right, false),
            [
                new GroupConfig(
                    "grp-office",
                    "Office",
                    true,
                    ExpandDirection.Left,
                    CollapseMode.ManualByWheel,
                    new AnchorPolicy(AnchorSource.FirstItem, true, true),
                    new DesktopBinding(@"C:\Users\Test\Desktop", @"C:\Users\Test\Desktop\Notepad.lnk", "Notepad.lnk", notepadPath),
                    [
                        new ItemConfig("item-notepad", "Notepad", ItemType.Shortcut, @"C:\Users\Test\Desktop\Notepad.lnk", notepadPath, string.Empty, Environment.SystemDirectory, IconSource.Shortcut, true, 0),
                        new ItemConfig("item-write", "Write", ItemType.Shortcut, @"C:\Users\Test\Desktop\Write.lnk", secondaryPath, string.Empty, Environment.SystemDirectory, IconSource.Shortcut, true, 1),
                    ],
                    new RuntimeState(GroupHealthStatus.Healthy, null, null, null, null, null, false, null))
            ]);
    }

    private sealed class FakeShortcutIconResolver : IShortcutIconResolver
    {
        private readonly ImageSource _icon;

        public FakeShortcutIconResolver(ImageSource icon)
        {
            _icon = icon;
        }

        public ImageSource? ResolveIcon(string? shortcutPath, string targetPath)
        {
            return _icon;
        }
    }
}
