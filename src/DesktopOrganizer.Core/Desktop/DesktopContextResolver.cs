using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;

namespace DesktopOrganizer.Core.Desktop;

public sealed class DesktopContextResolver
{
    private const uint ProcessVmOperation = 0x0008;
    private const uint ProcessVmRead = 0x0010;
    private const uint ProcessVmWrite = 0x0020;
    private const uint ProcessQueryInformation = 0x0400;

    private const int LvmFirst = 0x1000;
    private const int LvmGetItemCount = LvmFirst + 4;
    private const int LvmGetItemRect = LvmFirst + 14;
    private const int LvmGetItemTextW = LvmFirst + 115;
    private const int LvirBounds = 0;
    private const int MaxTextLength = 260;

    public IReadOnlyList<DesktopIconSnapshot> CaptureDesktopIcons()
    {
        var listViewHandle = FindDesktopListView();
        if (listViewHandle == IntPtr.Zero)
        {
            return [];
        }

        GetWindowThreadProcessId(listViewHandle, out var processId);
        using var processHandle = new SafeProcessHandle(OpenProcess(ProcessVmOperation | ProcessVmRead | ProcessVmWrite | ProcessQueryInformation, false, processId));
        if ((IntPtr)processHandle == IntPtr.Zero)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Unable to open explorer process for desktop enumeration.");
        }

        var iconCount = SendMessage(listViewHandle, LvmGetItemCount, IntPtr.Zero, IntPtr.Zero).ToInt32();
        var icons = new List<DesktopIconSnapshot>(iconCount);

        for (var index = 0; index < iconCount; index++)
        {
            var rect = TryReadItemBounds(listViewHandle, processHandle, index);
            var text = TryReadItemText(listViewHandle, processHandle, index);
            if (rect is null || string.IsNullOrWhiteSpace(text))
            {
                continue;
            }

            var topLeft = new NativePoint { X = rect.Value.Left, Y = rect.Value.Top };
            if (!ClientToScreen(listViewHandle, ref topLeft))
            {
                continue;
            }

            icons.Add(new DesktopIconSnapshot(
                text,
                text,
                topLeft.X,
                topLeft.Y,
                rect.Value.Right - rect.Value.Left,
                rect.Value.Bottom - rect.Value.Top));
        }

        return icons;
    }

    public DesktopIconSnapshot? ResolveAtScreenPoint(int screenX, int screenY)
    {
        if (!DesktopWindowClassifier.IsDesktopPoint(screenX, screenY))
        {
            return null;
        }

        var icons = CaptureDesktopIcons();
        return DesktopHitTester.HitTest(icons, screenX, screenY);
    }

    private static IntPtr FindDesktopListView()
    {
        var progman = FindWindow("Progman", null);
        var shellView = FindWindowEx(progman, IntPtr.Zero, "SHELLDLL_DefView", null);

        if (shellView == IntPtr.Zero)
        {
            var workerW = IntPtr.Zero;
            do
            {
                workerW = FindWindowEx(GetDesktopWindow(), workerW, "WorkerW", null);
                shellView = FindWindowEx(workerW, IntPtr.Zero, "SHELLDLL_DefView", null);
            }
            while (shellView == IntPtr.Zero && workerW != IntPtr.Zero);
        }

        if (shellView == IntPtr.Zero)
        {
            return IntPtr.Zero;
        }

        return FindWindowEx(shellView, IntPtr.Zero, "SysListView32", null);
    }

    private static NativeRect? TryReadItemBounds(IntPtr listViewHandle, IntPtr processHandle, int index)
    {
        var size = Marshal.SizeOf<NativeRect>();
        var remoteMemory = VirtualAllocEx(processHandle, IntPtr.Zero, (nuint)size, AllocationType.Commit | AllocationType.Reserve, MemoryProtection.ReadWrite);
        if (remoteMemory == IntPtr.Zero)
        {
            return null;
        }

        try
        {
            var input = new NativeRect { Left = LvirBounds };
            if (!WriteRemoteStruct(processHandle, remoteMemory, input))
            {
                return null;
            }

            _ = SendMessage(listViewHandle, LvmGetItemRect, (IntPtr)index, remoteMemory);
            return ReadRemoteStruct<NativeRect>(processHandle, remoteMemory);
        }
        finally
        {
            _ = VirtualFreeEx(processHandle, remoteMemory, nuint.Zero, FreeType.Release);
        }
    }

    private static string? TryReadItemText(IntPtr listViewHandle, IntPtr processHandle, int index)
    {
        var textBufferBytes = MaxTextLength * sizeof(char);
        var lvItemSize = Marshal.SizeOf<NativeLvItem>();

        var remoteText = VirtualAllocEx(processHandle, IntPtr.Zero, (nuint)textBufferBytes, AllocationType.Commit | AllocationType.Reserve, MemoryProtection.ReadWrite);
        if (remoteText == IntPtr.Zero)
        {
            return null;
        }

        var remoteItem = VirtualAllocEx(processHandle, IntPtr.Zero, (nuint)lvItemSize, AllocationType.Commit | AllocationType.Reserve, MemoryProtection.ReadWrite);
        if (remoteItem == IntPtr.Zero)
        {
            _ = VirtualFreeEx(processHandle, remoteText, nuint.Zero, FreeType.Release);
            return null;
        }

        try
        {
            var item = new NativeLvItem
            {
                Mask = 0x0001,
                Item = index,
                SubItem = 0,
                Text = remoteText,
                TextMax = MaxTextLength,
            };

            if (!WriteRemoteStruct(processHandle, remoteItem, item))
            {
                return null;
            }

            _ = SendMessage(listViewHandle, LvmGetItemTextW, (IntPtr)index, remoteItem);

            var buffer = new byte[textBufferBytes];
            if (!ReadProcessMemory(processHandle, remoteText, buffer, buffer.Length, out _))
            {
                return null;
            }

            var text = Encoding.Unicode.GetString(buffer);
            var nullIndex = text.IndexOf('\0');
            return nullIndex >= 0 ? text[..nullIndex] : text;
        }
        finally
        {
            _ = VirtualFreeEx(processHandle, remoteText, nuint.Zero, FreeType.Release);
            _ = VirtualFreeEx(processHandle, remoteItem, nuint.Zero, FreeType.Release);
        }
    }

    private static bool WriteRemoteStruct<T>(IntPtr processHandle, IntPtr remoteAddress, T value) where T : struct
    {
        var bytes = StructureToBytes(value);
        return WriteProcessMemory(processHandle, remoteAddress, bytes, bytes.Length, out _);
    }

    private static T? ReadRemoteStruct<T>(IntPtr processHandle, IntPtr remoteAddress) where T : struct
    {
        var size = Marshal.SizeOf<T>();
        var buffer = new byte[size];
        if (!ReadProcessMemory(processHandle, remoteAddress, buffer, size, out _))
        {
            return null;
        }

        return BytesToStructure<T>(buffer);
    }

    private static byte[] StructureToBytes<T>(T value) where T : struct
    {
        var size = Marshal.SizeOf<T>();
        var bytes = new byte[size];
        var handle = GCHandle.Alloc(bytes, GCHandleType.Pinned);

        try
        {
            Marshal.StructureToPtr(value, handle.AddrOfPinnedObject(), false);
            return bytes;
        }
        finally
        {
            handle.Free();
        }
    }

    private static T BytesToStructure<T>(byte[] bytes) where T : struct
    {
        var handle = GCHandle.Alloc(bytes, GCHandleType.Pinned);

        try
        {
            return Marshal.PtrToStructure<T>(handle.AddrOfPinnedObject());
        }
        finally
        {
            handle.Free();
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeLvItem
    {
        public uint Mask;
        public int Item;
        public int SubItem;
        public uint State;
        public uint StateMask;
        public IntPtr Text;
        public int TextMax;
        public int Image;
        public IntPtr Param;
        public int Indent;
        public int GroupId;
        public uint Columns;
        public IntPtr ColumnFormat;
        public int Group;
    }

    [Flags]
    private enum AllocationType : uint
    {
        Commit = 0x1000,
        Reserve = 0x2000,
    }

    [Flags]
    private enum MemoryProtection : uint
    {
        ReadWrite = 0x04,
    }

    [Flags]
    private enum FreeType : uint
    {
        Release = 0x8000,
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr FindWindow(string? className, string? windowName);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr FindWindowEx(IntPtr parentHandle, IntPtr childAfter, string? className, string? windowName);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr GetDesktopWindow();

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool ClientToScreen(IntPtr hWnd, ref NativePoint lpPoint);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr OpenProcess(uint desiredAccess, bool inheritHandle, uint processId);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr VirtualAllocEx(IntPtr hProcess, IntPtr lpAddress, nuint dwSize, AllocationType flAllocationType, MemoryProtection flProtect);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool VirtualFreeEx(IntPtr hProcess, IntPtr lpAddress, nuint dwSize, FreeType dwFreeType);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool ReadProcessMemory(IntPtr hProcess, IntPtr lpBaseAddress, byte[] lpBuffer, int dwSize, out IntPtr lpNumberOfBytesRead);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool WriteProcessMemory(IntPtr hProcess, IntPtr lpBaseAddress, byte[] lpBuffer, int nSize, out IntPtr lpNumberOfBytesWritten);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CloseHandle(IntPtr hObject);

    private sealed class SafeProcessHandle : IDisposable
    {
        private readonly IntPtr _handle;

        public SafeProcessHandle(IntPtr handle)
        {
            _handle = handle;
        }

        public static implicit operator IntPtr(SafeProcessHandle handle) => handle._handle;

        public void Dispose()
        {
            if (_handle != IntPtr.Zero)
            {
                _ = CloseHandle(_handle);
            }
        }
    }
}
