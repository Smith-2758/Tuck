using DesktopOrganizer.Shared.Configuration;

namespace DesktopOrganizer.Shared.Tests.Configuration;

public sealed class ConfigStoreTests : IDisposable
{
    private readonly string _tempDirectory;
    private readonly string _configPath;

    public ConfigStoreTests()
    {
        _tempDirectory = Path.Combine(Path.GetTempPath(), "desktop-organizer-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDirectory);
        _configPath = Path.Combine(_tempDirectory, "desktop-organizer.json");
    }

    [Fact]
    public async Task SaveAsync_writes_config_and_can_round_trip_it()
    {
        var configStore = new ConfigStore(_configPath);
        var config = CreateConfig();

        await configStore.SaveAsync(config, CancellationToken.None);
        var loadedConfig = await configStore.LoadAsync(CancellationToken.None);

        Assert.Equal("1.0.0", loadedConfig.SchemaVersion);
        Assert.Single(loadedConfig.Groups);
        Assert.Equal("Office", loadedConfig.Groups[0].Name);
        Assert.Equal(CollapseMode.AutoOnLeaveOrBlankClick, loadedConfig.Groups[0].CollapseMode);
    }

    [Fact]
    public async Task SaveAsync_replaces_target_without_leaving_temp_file_behind()
    {
        var configStore = new ConfigStore(_configPath);

        await configStore.SaveAsync(CreateConfig(), CancellationToken.None);

        Assert.True(File.Exists(_configPath));
        Assert.Empty(Directory.GetFiles(_tempDirectory, "*.tmp"));
    }

    [Fact]
    public async Task LoadAsync_throws_domain_exception_for_malformed_json()
    {
        await File.WriteAllTextAsync(_configPath, "{ invalid json", CancellationToken.None);
        var configStore = new ConfigStore(_configPath);

        await Assert.ThrowsAsync<ConfigStoreException>(() => configStore.LoadAsync(CancellationToken.None));
    }

    [Fact]
    public async Task SaveAsync_persists_anchor_suppressed_runtime_state()
    {
        var configStore = new ConfigStore(_configPath);
        var config = CreateConfig() with
        {
            Groups =
            [
                CreateConfig().Groups[0] with
                {
                    RuntimeState = new RuntimeState(
                        GroupHealthStatus.Warning,
                        null,
                        DateTimeOffset.Parse("2026-04-03T13:00:00+00:00"),
                        null,
                        null,
                        null,
                        true,
                        DateTimeOffset.Parse("2026-04-03T13:05:00+00:00"))
                }
            ]
        };

        await configStore.SaveAsync(config, CancellationToken.None);
        var loadedConfig = await configStore.LoadAsync(CancellationToken.None);

        Assert.True(loadedConfig.Groups[0].RuntimeState.AnchorSuppressedByUser);
        Assert.Equal(DateTimeOffset.Parse("2026-04-03T13:05:00+00:00"), loadedConfig.Groups[0].RuntimeState.AnchorSuppressedAt);
    }

    [Fact]
    public async Task SaveAsync_round_trips_show_expanded_app_names_setting()
    {
        var configStore = new ConfigStore(_configPath);
        var config = CreateConfig() with
        {
            GlobalSettings = CreateConfig().GlobalSettings with
            {
                ShowExpandedAppNames = true,
            },
        };

        await configStore.SaveAsync(config, CancellationToken.None);
        var loadedConfig = await configStore.LoadAsync(CancellationToken.None);

        Assert.True(loadedConfig.GlobalSettings.ShowExpandedAppNames);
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
            new GlobalSettings(true, true, 180, 72, LogLevel.Info, CollapseMode.AutoOnLeaveOrBlankClick, ExpandDirection.Right, false),
            [
                new GroupConfig(
                    "grp-office",
                    "Office",
                    true,
                    ExpandDirection.Right,
                    CollapseMode.AutoOnLeaveOrBlankClick,
                    new AnchorPolicy(AnchorSource.FirstItem, true, true),
                    new DesktopBinding(@"C:\Users\Test\Desktop", @"C:\Users\Test\Desktop\Word.lnk", "Word.lnk", @"C:\Program Files\Word\word.exe"),
                    [
                        new ItemConfig("item-word", "Word", ItemType.Shortcut, @"C:\Users\Test\Desktop\Word.lnk", @"C:\Program Files\Word\word.exe", string.Empty, @"C:\Program Files\Word", IconSource.Shortcut, true, 0),
                        new ItemConfig("item-excel", "Excel", ItemType.Shortcut, @"C:\Users\Test\Desktop\Excel.lnk", @"C:\Program Files\Excel\excel.exe", string.Empty, @"C:\Program Files\Excel", IconSource.Shortcut, true, 1),
                    ],
                    new RuntimeState(GroupHealthStatus.Healthy, null, DateTimeOffset.Parse("2026-04-03T13:00:00+00:00"), null, null, null, false, null))
            ]);
    }
}
