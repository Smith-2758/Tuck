using DesktopOrganizer.Core.Bootstrap;
using DesktopOrganizer.Core.Groups;
using DesktopOrganizer.Shared.Configuration;

namespace DesktopOrganizer.Core.Tests.Bootstrap;

public sealed class ConfiguredRuntimeLoaderTests : IDisposable
{
    private readonly string _tempDirectory;

    public ConfiguredRuntimeLoaderTests()
    {
        _tempDirectory = Path.Combine(Path.GetTempPath(), "desktop-organizer-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDirectory);
    }

    [Fact]
    public void ResolveConfigPath_returns_override_when_one_is_provided()
    {
        var loader = new ConfiguredRuntimeLoader(@"D:\repo\src\DesktopOrganizer.Core\bin\Debug\net8.0-windows");

        var resolvedPath = loader.ResolveConfigPath(@"D:\configs\desktop-organizer.json");

        Assert.Equal(@"D:\configs\desktop-organizer.json", resolvedPath);
    }

    [Fact]
    public void ResolveConfigPath_falls_back_to_samples_file_from_base_directory()
    {
        var loader = new ConfiguredRuntimeLoader(@"D:\repo\src\DesktopOrganizer.Core\bin\Debug\net8.0-windows");

        var resolvedPath = loader.ResolveConfigPath(null);

        Assert.Equal(@"D:\repo\samples\desktop-organizer.sample.json", resolvedPath);
    }

    [Fact]
    public async Task LoadFirstEnabledAsync_returns_runtime_for_first_usable_group()
    {
        var configPath = Path.Combine(_tempDirectory, "desktop-organizer.json");
        var configStore = new ConfigStore(configPath);
        await configStore.SaveAsync(CreateConfig(), CancellationToken.None);

        var loader = new ConfiguredRuntimeLoader(_tempDirectory);

        var runtime = await loader.LoadFirstEnabledAsync(configPath, CancellationToken.None);

        Assert.NotNull(runtime);
        Assert.Equal("grp-office", runtime!.Session.GroupId);
        Assert.Single(runtime.LaunchTargets);
        Assert.Equal("word.exe", runtime.LaunchTargets[0].TargetPath);
    }

    [Fact]
    public async Task LoadStateAsync_returns_config_path_config_and_runtime_together()
    {
        var configPath = Path.Combine(_tempDirectory, "desktop-organizer.json");
        await new ConfigStore(configPath).SaveAsync(CreateConfig(), CancellationToken.None);
        var loader = new ConfiguredRuntimeLoader(_tempDirectory);

        var state = await loader.LoadStateAsync(configPath, CancellationToken.None);

        Assert.Equal(configPath, state.ConfigPath);
        Assert.Equal("1.0.0", state.Config.SchemaVersion);
        Assert.NotNull(state.Runtime);
        Assert.Equal("grp-office", state.Runtime!.Session.GroupId);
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
            new GlobalSettings(true, true, 180, 72, LogLevel.Info, CollapseMode.AutoOnLeaveOrBlankClick, ExpandDirection.Right),
            [
                new GroupConfig(
                    "grp-empty",
                    "Empty",
                    true,
                    ExpandDirection.Left,
                    CollapseMode.ManualByWheel,
                    new AnchorPolicy(AnchorSource.FirstItem, true, true),
                    new DesktopBinding(@"C:\Users\Test\Desktop", null, null, null),
                    [new ItemConfig("disabled", "Disabled", ItemType.Shortcut, null, "disabled.exe", string.Empty, null, IconSource.Shortcut, false, 0)],
                    new RuntimeState(GroupHealthStatus.Healthy, null, null, null, null, null, false, null)),
                new GroupConfig(
                    "grp-office",
                    "Office",
                    true,
                    ExpandDirection.Right,
                    CollapseMode.AutoOnLeaveOrBlankClick,
                    new AnchorPolicy(AnchorSource.FirstItem, true, true),
                    new DesktopBinding(@"C:\Users\Test\Desktop", @"C:\Users\Test\Desktop\Word.lnk", "Word.lnk", "word.exe"),
                    [new ItemConfig("item-word", "Word", ItemType.Shortcut, null, "word.exe", string.Empty, null, IconSource.Shortcut, true, 0)],
                    new RuntimeState(GroupHealthStatus.Healthy, null, null, null, null, null, false, null)),
            ]);
    }
}
