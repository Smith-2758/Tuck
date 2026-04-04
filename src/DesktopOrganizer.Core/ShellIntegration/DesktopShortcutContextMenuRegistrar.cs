using Microsoft.Win32;

namespace DesktopOrganizer.Core.ShellIntegration;

public sealed class DesktopShortcutContextMenuRegistrar
{
    private const string ShellKeyPath = @"Software\Classes\lnkfile\shell\DesktopOrganizer.CreateGroup";

    public void EnsureRegistered(string executablePath, string configPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(executablePath);
        ArgumentException.ThrowIfNullOrWhiteSpace(configPath);

        using var shellKey = Registry.CurrentUser.CreateSubKey(ShellKeyPath, writable: true)
            ?? throw new InvalidOperationException("Unable to create the Desktop Organizer shell integration registry key.");
        shellKey.SetValue(null, "使用 Desktop Organizer 创建分组", RegistryValueKind.String);
        shellKey.SetValue("Icon", executablePath, RegistryValueKind.String);

        using var commandKey = shellKey.CreateSubKey("command", writable: true)
            ?? throw new InvalidOperationException("Unable to create the Desktop Organizer shell command registry key.");
        commandKey.SetValue(null, BuildCommand(executablePath, configPath), RegistryValueKind.String);
    }

    internal static string BuildCommand(string executablePath, string configPath)
    {
        return $"\"{executablePath}\" create-group-from-shortcut \"{configPath}\" \"%1\"";
    }
}
