using System.Text.RegularExpressions;

namespace DesktopOrganizer.Dashboard.Tests.Artifacts;

public sealed class LauncherScriptTests
{
    [Fact]
    public async Task StartScript_launches_dashboard_and_core_with_shared_config_environment()
    {
        var scriptPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "Start-DesktopOrganizer.ps1"));
        var script = await File.ReadAllTextAsync(scriptPath, CancellationToken.None);

        Assert.Contains("DESKTOP_ORGANIZER_CONFIG_PATH", script, StringComparison.Ordinal);
        Assert.Contains("DesktopOrganizer.Dashboard.csproj", script, StringComparison.Ordinal);
        Assert.Contains("DesktopOrganizer.Core.csproj", script, StringComparison.Ordinal);
        Assert.Contains("m0-demo", script, StringComparison.Ordinal);
        Assert.True(Regex.Matches(script, "Start-Process", RegexOptions.CultureInvariant).Count >= 2,
            "The launcher should open separate terminals for Dashboard and Core.");
    }
}
