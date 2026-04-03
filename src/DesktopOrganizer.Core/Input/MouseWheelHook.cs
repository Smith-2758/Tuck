using System.Runtime.InteropServices;

namespace DesktopOrganizer.Core.Input;

public sealed class MouseWheelHook : IDisposable
{
    private const int WhMouseLl = 14;
    private const int WmMouseWheel = 0x020A;

    private readonly Action<WheelEvent> _onWheelEvent;
    private readonly LowLevelMouseProc _hookCallback;
    private IntPtr _hookHandle;
    private bool _installed;

    public MouseWheelHook(Action<WheelEvent> onWheelEvent)
    {
        _onWheelEvent = onWheelEvent;
        _hookCallback = HookCallback;
    }

    public void Install()
    {
        if (_installed)
        {
            return;
        }

        using var process = System.Diagnostics.Process.GetCurrentProcess();
        using var module = process.MainModule ?? throw new InvalidOperationException("Unable to resolve current process module.");

        var moduleHandle = GetModuleHandle(module.ModuleName);
        _hookHandle = SetWindowsHookEx(WhMouseLl, _hookCallback, moduleHandle, 0);

        if (_hookHandle == IntPtr.Zero)
        {
            throw new InvalidOperationException($"Failed to install mouse hook. Win32={Marshal.GetLastWin32Error()}");
        }

        _installed = true;
    }

    public void Dispose()
    {
        if (!_installed)
        {
            return;
        }

        UnhookWindowsHookEx(_hookHandle);
        _hookHandle = IntPtr.Zero;
        _installed = false;
    }

    private IntPtr HookCallback(int code, IntPtr wParam, IntPtr lParam)
    {
        if (code >= 0 && wParam == (IntPtr)WmMouseWheel)
        {
            var hookData = Marshal.PtrToStructure<MsllHookStruct>(lParam);
            var wheelEvent = WheelEvent.FromRawMouseData(hookData.MouseData, hookData.Point.X, hookData.Point.Y, DateTimeOffset.UtcNow);
            _onWheelEvent(wheelEvent);
        }

        return CallNextHookEx(_hookHandle, code, wParam, lParam);
    }

    private delegate IntPtr LowLevelMouseProc(int code, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    private readonly struct NativePoint
    {
        public int X { get; init; }
        public int Y { get; init; }
    }

    [StructLayout(LayoutKind.Sequential)]
    private readonly struct MsllHookStruct
    {
        public NativePoint Point { get; init; }
        public uint MouseData { get; init; }
        public uint Flags { get; init; }
        public uint Time { get; init; }
        public nint DwExtraInfo { get; init; }
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc lpfn, IntPtr hMod, uint dwThreadId);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr GetModuleHandle(string? lpModuleName);
}
