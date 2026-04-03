using DesktopOrganizer.Core.Shortcuts;
using DesktopOrganizer.Shared.Configuration;

namespace DesktopOrganizer.Core.Tests.Shortcuts;

public sealed class WindowsShortcutFileWriterTests : IDisposable
{
    private readonly string _tempDirectory;

    public WindowsShortcutFileWriterTests()
    {
        _tempDirectory = Path.Combine(Path.GetTempPath(), "desktop-organizer-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDirectory);
    }

    [Fact]
    public async Task CreateOrUpdateAsync_writes_windows_shortcut_with_target_metadata()
    {
        var shortcutPath = Path.Combine(_tempDirectory, "OfficeAnchor.lnk");
        var writer = new WindowsShortcutFileWriter();
        var targetPath = Path.Combine(Environment.SystemDirectory, "cmd.exe");
        var item = new ItemConfig(
            "item-excel",
            "Excel",
            ItemType.Shortcut,
            Path.Combine(_tempDirectory, "Excel.lnk"),
            targetPath,
            "/safe",
            _tempDirectory,
            IconSource.Shortcut,
            true,
            1);

        await writer.CreateOrUpdateAsync(shortcutPath, item, CancellationToken.None);

        Assert.True(File.Exists(shortcutPath));

        var shortcut = ReadShortcut(shortcutPath);
        Assert.Equal(targetPath, shortcut.TargetPath, ignoreCase: true);
        Assert.Equal("/safe", shortcut.Arguments);
        Assert.Equal(_tempDirectory, shortcut.WorkingDirectory);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDirectory))
        {
            Directory.Delete(_tempDirectory, recursive: true);
        }
    }

    private static ShortcutMetadata ReadShortcut(string shortcutPath)
    {
        var shellType = Type.GetTypeFromProgID("WScript.Shell") ?? throw new InvalidOperationException("WScript.Shell COM object is unavailable.");
        dynamic shell = Activator.CreateInstance(shellType) ?? throw new InvalidOperationException("Unable to create WScript.Shell COM instance.");
        dynamic shortcut = shell.CreateShortcut(shortcutPath);

        return new ShortcutMetadata(
            TargetPath: (string)shortcut.TargetPath,
            Arguments: (string)shortcut.Arguments,
            WorkingDirectory: (string)shortcut.WorkingDirectory);
    }

    private sealed record ShortcutMetadata(string TargetPath, string Arguments, string WorkingDirectory);
}
