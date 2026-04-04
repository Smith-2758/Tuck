using DesktopOrganizer.Core.Shortcuts;
using DesktopOrganizer.Shared.Configuration;

namespace DesktopOrganizer.Core.Tests.Shortcuts;

public sealed class ShortcutGroupCreationServiceTests : IDisposable
{
    private readonly string _tempDirectory;
    private readonly string _configPath;
    private readonly string _desktopDirectory;
    private readonly string _shortcutPath;

    public ShortcutGroupCreationServiceTests()
    {
        _tempDirectory = Path.Combine(Path.GetTempPath(), "desktop-organizer-shortcut-group-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDirectory);
        _desktopDirectory = Path.Combine(_tempDirectory, "Desktop");
        Directory.CreateDirectory(_desktopDirectory);
        _configPath = Path.Combine(_tempDirectory, "desktop-organizer.json");
        _shortcutPath = Path.Combine(_desktopDirectory, "Word.lnk");
    }

    [Fact]
    public async Task CreateGroupAsync_appends_new_group_with_clicked_shortcut_as_anchor()
    {
        await new ConfigStore(_configPath).SaveAsync(CreateConfig(), CancellationToken.None);
        var service = new ShortcutGroupCreationService(new FakeShortcutMetadataReader(new ShortcutTargetMetadata(
            "Word",
            _shortcutPath,
            @"C:\Apps\Word.exe",
            string.Empty,
            @"C:\Apps")));

        var result = await service.CreateGroupAsync(_configPath, _shortcutPath, CancellationToken.None);
        var updatedConfig = await new ConfigStore(_configPath).LoadAsync(CancellationToken.None);
        var createdGroup = Assert.Single(updatedConfig.Groups.Where(group => group.Id == result.GroupId));

        Assert.True(result.Persisted);
        Assert.Equal("Word", createdGroup.Name);
        Assert.Equal(_shortcutPath, createdGroup.DesktopBinding.ManagedAnchorShortcutPath);
        Assert.Equal("Word.lnk", createdGroup.DesktopBinding.LastKnownAnchorShortcutName);
        Assert.Equal(@"C:\Apps\Word.exe", createdGroup.DesktopBinding.LastKnownAnchorTargetPath);
        Assert.Single(createdGroup.Items);
        Assert.Equal(0, createdGroup.Items[0].Order);
        Assert.Equal(@"C:\Apps\Word.exe", createdGroup.Items[0].TargetPath);
    }

    [Fact]
    public async Task CreateGroupAsync_skips_shortcut_that_is_already_managed()
    {
        await new ConfigStore(_configPath).SaveAsync(CreateConfig(existingShortcutPath: _shortcutPath), CancellationToken.None);
        var service = new ShortcutGroupCreationService(new FakeShortcutMetadataReader(new ShortcutTargetMetadata(
            "Word",
            _shortcutPath,
            @"C:\Apps\Word.exe",
            string.Empty,
            @"C:\Apps")));

        var result = await service.CreateGroupAsync(_configPath, _shortcutPath, CancellationToken.None);
        var updatedConfig = await new ConfigStore(_configPath).LoadAsync(CancellationToken.None);

        Assert.False(result.Persisted);
        Assert.Single(updatedConfig.Groups);
    }

    [Fact]
    public async Task CreateGroupAsync_uses_unique_name_when_same_shortcut_name_already_exists()
    {
        await new ConfigStore(_configPath).SaveAsync(CreateConfig(existingGroupName: "Word"), CancellationToken.None);
        var service = new ShortcutGroupCreationService(new FakeShortcutMetadataReader(new ShortcutTargetMetadata(
            "Word",
            _shortcutPath,
            @"C:\Apps\Word.exe",
            string.Empty,
            @"C:\Apps")));

        var result = await service.CreateGroupAsync(_configPath, _shortcutPath, CancellationToken.None);
        var updatedConfig = await new ConfigStore(_configPath).LoadAsync(CancellationToken.None);
        var createdGroup = Assert.Single(updatedConfig.Groups.Where(group => group.Id == result.GroupId));

        Assert.Equal("Word 2", createdGroup.Name);
    }

    [Fact]
    public async Task CreateGroupAsync_inserts_new_group_first_so_core_can_activate_it_immediately()
    {
        await new ConfigStore(_configPath).SaveAsync(CreateConfig(), CancellationToken.None);
        var service = new ShortcutGroupCreationService(new FakeShortcutMetadataReader(new ShortcutTargetMetadata(
            "Word",
            _shortcutPath,
            @"C:\Apps\Word.exe",
            string.Empty,
            @"C:\Apps")));

        var result = await service.CreateGroupAsync(_configPath, _shortcutPath, CancellationToken.None);
        var updatedConfig = await new ConfigStore(_configPath).LoadAsync(CancellationToken.None);

        Assert.Equal(result.GroupId, updatedConfig.Groups[0].Id);
        Assert.Equal(_shortcutPath, updatedConfig.Groups[0].DesktopBinding.ManagedAnchorShortcutPath);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDirectory))
        {
            Directory.Delete(_tempDirectory, recursive: true);
        }
    }

    private AppConfig CreateConfig(string existingGroupName = "Office", string? existingShortcutPath = null)
    {
        return new AppConfig(
            "1.0.0",
            "1.0.0",
            new GlobalSettings(true, true, 180, 24, LogLevel.Info, CollapseMode.AutoOnLeaveOrBlankClick, ExpandDirection.Right),
            [
                new GroupConfig(
                    "grp-office",
                    existingGroupName,
                    true,
                    ExpandDirection.Right,
                    CollapseMode.AutoOnLeaveOrBlankClick,
                    new AnchorPolicy(AnchorSource.FirstItem, true, true),
                    new DesktopBinding(_desktopDirectory, existingShortcutPath, existingShortcutPath is null ? null : Path.GetFileName(existingShortcutPath), @"C:\Apps\Excel.exe"),
                    existingShortcutPath is null
                        ? [new ItemConfig("item-excel", "Excel", ItemType.Shortcut, Path.Combine(_desktopDirectory, "Excel.lnk"), @"C:\Apps\Excel.exe", string.Empty, @"C:\Apps", IconSource.Shortcut, true, 0)]
                        : [new ItemConfig("item-word", "Word", ItemType.Shortcut, existingShortcutPath, @"C:\Apps\Word.exe", string.Empty, @"C:\Apps", IconSource.Shortcut, true, 0)],
                    new RuntimeState(GroupHealthStatus.Healthy, null, null, null, null, null, false, null))
            ]);
    }

    private sealed class FakeShortcutMetadataReader : IShortcutMetadataReader
    {
        private readonly ShortcutTargetMetadata _metadata;

        public FakeShortcutMetadataReader(ShortcutTargetMetadata metadata)
        {
            _metadata = metadata;
        }

        public ShortcutTargetMetadata Read(string shortcutPath)
        {
            Assert.Equal(_metadata.ShortcutPath, shortcutPath);
            return _metadata;
        }
    }
}
