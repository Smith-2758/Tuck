using DesktopOrganizer.Core.Bootstrap;

namespace DesktopOrganizer.Core;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        var options = CoreRuntimeOptions.Parse(args);
        using var host = new CoreHost(options, Console.Out);
        return host.Run();
    }
}
