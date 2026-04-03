namespace DesktopOrganizer.Core.Bootstrap;

public sealed record CoreRuntimeOptions(CoreRuntimeMode Mode)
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
            _ => throw new ArgumentException($"Unknown runtime mode '{args[0]}'.", nameof(args)),
        };
    }
}
