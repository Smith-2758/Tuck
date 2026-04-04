namespace DesktopOrganizer.Core.Bootstrap;

public sealed record CoreRuntimeOptions(CoreRuntimeMode Mode, string? ConfigPath = null, string? ShortcutPath = null)
{
    public static CoreRuntimeOptions Parse(string[] args)
    {
        if (args.Length == 0)
        {
            return new CoreRuntimeOptions(CoreRuntimeMode.Core);
        }

        return args[0].Trim().ToLowerInvariant() switch
        {
            "core" => new CoreRuntimeOptions(CoreRuntimeMode.Core),
            "wheel-probe" => new CoreRuntimeOptions(CoreRuntimeMode.WheelProbe),
            "desktop-probe" => new CoreRuntimeOptions(CoreRuntimeMode.DesktopProbe),
            "overlay-probe" => new CoreRuntimeOptions(CoreRuntimeMode.OverlayProbe),
            "m0-demo" => new CoreRuntimeOptions(CoreRuntimeMode.M0Demo),
            "create-group-from-shortcut" => ParseCreateGroupFromShortcut(args),
            _ => throw new ArgumentException($"Unknown runtime mode '{args[0]}'.", nameof(args)),
        };
    }

    private static CoreRuntimeOptions ParseCreateGroupFromShortcut(string[] args)
    {
        if (args.Length < 3)
        {
            throw new ArgumentException("The 'create-group-from-shortcut' mode requires <config-path> and <shortcut-path> arguments.", nameof(args));
        }

        return new CoreRuntimeOptions(CoreRuntimeMode.CreateGroupFromShortcut, args[1], args[2]);
    }
}
