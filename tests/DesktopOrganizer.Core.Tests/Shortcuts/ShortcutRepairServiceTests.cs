using DesktopOrganizer.Core.Groups;
using DesktopOrganizer.Core.Shortcuts;
using DesktopOrganizer.Core.Watchers;
using DesktopOrganizer.Shared.Configuration;

namespace DesktopOrganizer.Core.Tests.Shortcuts;

public sealed class ShortcutRepairServiceTests : IDisposable
{
    private readonly string _tempDirectory;
    private readonly string _desktopDirectory;
    private readonly string _configPath;

    public ShortcutRepairServiceTests()
    {
        _tempDirectory = Path.Combine(Path.GetTempPath(), "desktop-organizer-tests", Guid.NewGuid().ToString("N"));
        _desktopDirectory = Path.Combine(_tempDirectory, "Desktop");
        _configPath = Path.Combine(_tempDirectory, "desktop-organizer.json");
        Directory.CreateDirectory(_desktopDirectory);
    }

    [Fact]
    public async Task HandleShortcutChangeAsync_persists_promoted_anchor_when_managed_anchor_is_deleted()
    {
        var anchorPath = Path.Combine(_desktopDirectory, "OfficeAnchor.lnk");
        var currentConfig = CreateConfig(anchorPath);
        var store = new ConfigStore(_configPath);
        await store.SaveAsync(currentConfig, CancellationToken.None);

        var service = new ShortcutRepairService(new FakeShortcutFileWriter());
        var change = new DesktopShortcutWatchEvent(anchorPath, DesktopShortcutChangeType.Deleted, DateTimeOffset.Parse("2026-04-03T16:00:00+00:00"));

        var result = await service.HandleShortcutChangeAsync(
            _configPath,
            currentConfig,
            GroupSessionFactory.CreateFirstEnabled(currentConfig),
            change,
            CancellationToken.None);

        var persistedConfig = await store.LoadAsync(CancellationToken.None);
        var persistedGroup = persistedConfig.Groups.Single();

        Assert.True(result.Persisted);
        Assert.Equal(AnchorPromotionAction.Promoted, result.PromotionResult.Action);
        Assert.Equal("OfficeAnchor.lnk", result.UpdatedConfig.Groups[0].DesktopBinding.LastKnownAnchorShortcutName);
        Assert.Equal("excel.exe", result.UpdatedConfig.Groups[0].DesktopBinding.LastKnownAnchorTargetPath);
        Assert.Equal("excel.exe", persistedGroup.DesktopBinding.LastKnownAnchorTargetPath);
        Assert.Equal(DateTimeOffset.Parse("2026-04-03T16:00:00+00:00"), persistedGroup.RuntimeState.LastSelfHealAt);
        Assert.True(File.Exists(anchorPath));
    }

    [Fact]
    public async Task HandleShortcutChangeAsync_ignores_deletions_for_unmanaged_shortcuts()
    {
        var anchorPath = Path.Combine(_desktopDirectory, "OfficeAnchor.lnk");
        var currentConfig = CreateConfig(anchorPath);
        var store = new ConfigStore(_configPath);
        await store.SaveAsync(currentConfig, CancellationToken.None);

        var service = new ShortcutRepairService(new FakeShortcutFileWriter());
        var change = new DesktopShortcutWatchEvent(Path.Combine(_desktopDirectory, "OtherShortcut.lnk"), DesktopShortcutChangeType.Deleted, DateTimeOffset.Parse("2026-04-03T16:05:00+00:00"));

        var result = await service.HandleShortcutChangeAsync(
            _configPath,
            currentConfig,
            GroupSessionFactory.CreateFirstEnabled(currentConfig),
            change,
            CancellationToken.None);

        var persistedConfig = await store.LoadAsync(CancellationToken.None);

        Assert.False(result.Persisted);
        Assert.Equal(AnchorPromotionAction.None, result.PromotionResult.Action);
        Assert.Equal("word.exe", persistedConfig.Groups[0].DesktopBinding.LastKnownAnchorTargetPath);
    }

    [Fact]
    public async Task HandleShortcutChangeAsync_matches_managed_anchor_path_after_expanding_environment_variables()
    {
        var anchorPath = Path.Combine(_desktopDirectory, "OfficeAnchor.lnk");
        var managedAnchorPath = $"%TEMP%\\desktop-organizer-tests\\{Path.GetFileName(_tempDirectory)}\\Desktop\\OfficeAnchor.lnk";
        var currentConfig = CreateConfig(managedAnchorPath);
        var store = new ConfigStore(_configPath);
        await store.SaveAsync(currentConfig, CancellationToken.None);

        var service = new ShortcutRepairService(new FakeShortcutFileWriter());
        var change = new DesktopShortcutWatchEvent(anchorPath, DesktopShortcutChangeType.Deleted, DateTimeOffset.Parse("2026-04-03T16:10:00+00:00"));

        var result = await service.HandleShortcutChangeAsync(
            _configPath,
            currentConfig,
            GroupSessionFactory.CreateFirstEnabled(currentConfig),
            change,
            CancellationToken.None);

        Assert.True(result.Persisted);
        Assert.Equal(AnchorPromotionAction.Promoted, result.PromotionResult.Action);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDirectory))
        {
            Directory.Delete(_tempDirectory, recursive: true);
        }
    }

    private AppConfig CreateConfig(string anchorPath)
    {
        return new AppConfig(
            "1.0.0",
            "1.0.0",
            new GlobalSettings(true, true, 180, 72, LogLevel.Info, CollapseMode.AutoOnLeaveOrBlankClick, ExpandDirection.Right),
            [
                new GroupConfig(
                    "grp-office",
                    "Office",
                    true,
                    ExpandDirection.Right,
                    CollapseMode.AutoOnLeaveOrBlankClick,
                    new AnchorPolicy(AnchorSource.FirstItem, true, false),
                    new DesktopBinding(_desktopDirectory, anchorPath, "OfficeAnchor.lnk", "word.exe"),
                    [
                        new ItemConfig("item-word", "Word", ItemType.Shortcut, anchorPath, "word.exe", string.Empty, null, IconSource.Shortcut, true, 0),
                        new ItemConfig("item-excel", "Excel", ItemType.Shortcut, Path.Combine(_desktopDirectory, "Excel.lnk"), "excel.exe", string.Empty, null, IconSource.Shortcut, true, 1),
                    ],
                    new RuntimeState(GroupHealthStatus.Healthy, null, null, null, null, null, false, null))
            ]);
    }

    private sealed class FakeShortcutFileWriter : IShortcutFileWriter
    {
        public Task CreateOrUpdateAsync(string shortcutPath, ItemConfig item, CancellationToken cancellationToken)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(shortcutPath) ?? ".");
            return File.WriteAllTextAsync(shortcutPath, item.TargetPath, cancellationToken);
        }
    }
}
