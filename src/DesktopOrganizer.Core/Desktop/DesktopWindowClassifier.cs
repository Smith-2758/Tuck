using System.Runtime.InteropServices;
using System.Text;

namespace DesktopOrganizer.Core.Desktop;

public static class DesktopWindowClassifier
{
    private const uint GaParent = 1;

    public static bool IsDesktopPoint(int screenX, int screenY)
    {
        var windowHandle = WindowFromPoint(new NativePoint(screenX, screenY));
        while (windowHandle != IntPtr.Zero)
        {
            if (IsDesktopClassName(GetClassName(windowHandle)))
            {
                return true;
            }

            windowHandle = GetAncestor(windowHandle, GaParent);
        }

        return false;
    }

    public static bool IsDesktopClassName(string? className)
    {
        return className switch
        {
            "SysListView32" => true,
            "SHELLDLL_DefView" => true,
            "Progman" => true,
            "WorkerW" => true,
            _ => false,
        };
    }

    private static string? GetClassName(IntPtr windowHandle)
    {
        var buffer = new StringBuilder(256);
        return GetClassName(windowHandle, buffer, buffer.Capacity) <= 0 ? null : buffer.ToString();
    }

    [DllImport("user32.dll")]
    private static extern IntPtr WindowFromPoint(NativePoint point);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

    [DllImport("user32.dll")]
    private static extern IntPtr GetAncestor(IntPtr hWnd, uint gaFlags);

    [StructLayout(LayoutKind.Sequential)]
    private readonly struct NativePoint
    {
        public NativePoint(int x, int y)
        {
            X = x;
            Y = y;
        }

        public int X { get; }

        public int Y { get; }
    }
}
