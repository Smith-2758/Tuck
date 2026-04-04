using DesktopOrganizer.Dashboard.Services;

namespace DesktopOrganizer.Dashboard.Tests.Services;

public sealed class DashboardConfigServiceTests : IDisposable
{
    private readonly string _tempDirectory;

    public DashboardConfigServiceTests()
    {
        _tempDirectory = Path.Combine(Path.GetTempPath(), "desktop-organizer-dashboard-service-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDirectory);
    }

    [Fact]
    public void ResolveConfigPath_resolves_relative_config_path_against_base_directory()
    {
        var resolvedPath = DashboardConfigService.ResolveConfigPath("configs\\desktop-organizer.json", _tempDirectory);

        Assert.Equal(Path.Combine(_tempDirectory, "configs", "desktop-organizer.json"), resolvedPath);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDirectory))
        {
            Directory.Delete(_tempDirectory, recursive: true);
        }
    }
}
