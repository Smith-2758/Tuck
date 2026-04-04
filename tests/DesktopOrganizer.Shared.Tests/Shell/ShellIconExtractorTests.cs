using DesktopOrganizer.Shared.Shell;
using System.Drawing;
using System.Runtime.Versioning;

namespace DesktopOrganizer.Shared.Tests.Shell;

[SupportedOSPlatform("windows")]
public sealed class ShellIconExtractorTests
{
    [Fact]
    public void ExtractLargeIcon_returns_null_for_missing_path()
    {
        var icon = ShellIconExtractor.ExtractLargeIcon(@"C:\missing\desktop-organizer\ghost.exe");

        Assert.Null(icon);
    }

    [Fact]
    public void ExtractLargeIcon_returns_high_resolution_icon_for_system_file()
    {
        var systemFile = Path.Combine(Environment.SystemDirectory, "notepad.exe");
        Assert.True(File.Exists(systemFile), $"Expected system file at '{systemFile}'.");

        using var icon = ShellIconExtractor.ExtractLargeIcon(systemFile);

        Assert.NotNull(icon);
        Assert.True(icon!.Width >= 48, $"Expected large icon width >= 48 but got {icon.Width}.");
        Assert.True(icon.Height >= 48, $"Expected large icon height >= 48 but got {icon.Height}.");
    }
}
