using DesktopOrganizer.Dashboard.ViewModels;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace DesktopOrganizer.Dashboard.Services;

public sealed class ShortcutMetadataResolver : IShortcutIconResolver
{
    public ShortcutItemDraft Resolve(string shortcutPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(shortcutPath);

        var expandedShortcutPath = Path.GetFullPath(Environment.ExpandEnvironmentVariables(shortcutPath));
        var shellLink = (IShellLinkW)new ShellLink();

        try
        {
            var persistFile = (IPersistFile)shellLink;
            Marshal.ThrowExceptionForHR(persistFile.Load(expandedShortcutPath, 0));

            var targetPath = ReadString(buffer => shellLink.GetPath(buffer, buffer.Capacity, IntPtr.Zero, 0));
            var arguments = ReadString(buffer => shellLink.GetArguments(buffer, buffer.Capacity));
            var workingDirectory = ReadString(buffer => shellLink.GetWorkingDirectory(buffer, buffer.Capacity));

            var iconPath = ReadString(buffer => shellLink.GetIconLocation(buffer, buffer.Capacity, out _));
            var icon = ResolveIconInternal(expandedShortcutPath, targetPath, iconPath);

            return new ShortcutItemDraft(
                Path.GetFileNameWithoutExtension(expandedShortcutPath),
                expandedShortcutPath,
                string.IsNullOrWhiteSpace(targetPath) ? expandedShortcutPath : targetPath,
                arguments,
                string.IsNullOrWhiteSpace(workingDirectory) ? null : workingDirectory,
                icon);
        }
        finally
        {
            if (Marshal.IsComObject(shellLink))
            {
                Marshal.FinalReleaseComObject(shellLink);
            }
        }
    }

    public ImageSource? ResolveIcon(string? shortcutPath, string targetPath)
    {
        return ResolveIconInternal(shortcutPath, targetPath, null);
    }

    private ImageSource? ResolveIconInternal(string? shortcutPath, string? targetPath, string? iconPath)
    {
        try
        {
            Icon? icon = null;

            // Try icon location from shortcut first
            if (!string.IsNullOrWhiteSpace(iconPath))
            {
                var parts = iconPath.Split(',');
                var path = parts[0];
                var index = parts.Length > 1 && int.TryParse(parts[1], out var i) ? i : 0;

                if (File.Exists(path))
                {
                    icon = ExtractIconFromFile(path, index);
                }
            }

            // Try target executable
            if (icon == null && !string.IsNullOrWhiteSpace(targetPath) && File.Exists(targetPath))
            {
                icon = Icon.ExtractAssociatedIcon(targetPath);
            }

            // Try shortcut file itself
            if (icon == null && !string.IsNullOrWhiteSpace(shortcutPath) && File.Exists(shortcutPath))
            {
                icon = Icon.ExtractAssociatedIcon(shortcutPath);
            }

            return icon != null ? ConvertToImageSource(icon) : null;
        }
        catch
        {
            return null;
        }
    }

    private static Icon? ExtractIconFromFile(string path, int index)
    {
        try
        {
            var iconPtr = ExtractIcon(IntPtr.Zero, path, index);
            return iconPtr != IntPtr.Zero ? Icon.FromHandle(iconPtr) : null;
        }
        catch
        {
            return null;
        }
    }

    private static ImageSource? ConvertToImageSource(Icon icon)
    {
        try
        {
            var bitmap = icon.ToBitmap();
            var hBitmap = bitmap.GetHbitmap();

            try
            {
                return Imaging.CreateBitmapSourceFromHBitmap(
                    hBitmap,
                    IntPtr.Zero,
                    Int32Rect.Empty,
                    BitmapSizeOptions.FromEmptyOptions());
            }
            finally
            {
                DeleteObject(hBitmap);
            }
        }
        catch
        {
            return null;
        }
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr ExtractIcon(IntPtr hInst, string lpszExeFileName, int nIconIndex);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr hObject);

    private static string ReadString(Func<StringBuilder, int> read)
    {
        var buffer = new StringBuilder(260);
        Marshal.ThrowExceptionForHR(read(buffer));
        return buffer.ToString();
    }

    [ComImport]
    [Guid("00021401-0000-0000-C000-000000000046")]
    private class ShellLink
    {
    }

    [ComImport]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [Guid("000214F9-0000-0000-C000-000000000046")]
    private interface IShellLinkW
    {
        [PreserveSig] int GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszFile, int cchMaxPath, IntPtr pfd, uint fFlags);
        [PreserveSig] int GetIDList(out IntPtr ppidl);
        [PreserveSig] int SetIDList(IntPtr pidl);
        [PreserveSig] int GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszName, int cchMaxName);
        [PreserveSig] int SetDescription([MarshalAs(UnmanagedType.LPWStr)] string pszName);
        [PreserveSig] int GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszDir, int cchMaxPath);
        [PreserveSig] int SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string pszDir);
        [PreserveSig] int GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszArgs, int cchMaxPath);
        [PreserveSig] int SetArguments([MarshalAs(UnmanagedType.LPWStr)] string pszArgs);
        [PreserveSig] int GetHotkey(out short pwHotkey);
        [PreserveSig] int SetHotkey(short wHotkey);
        [PreserveSig] int GetShowCmd(out int piShowCmd);
        [PreserveSig] int SetShowCmd(int iShowCmd);
        [PreserveSig] int GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszIconPath, int cchIconPath, out int piIcon);
        [PreserveSig] int SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string pszIconPath, int iIcon);
        [PreserveSig] int SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string pszPathRel, uint dwReserved);
        [PreserveSig] int Resolve(IntPtr hwnd, uint fFlags);
        [PreserveSig] int SetPath([MarshalAs(UnmanagedType.LPWStr)] string pszFile);
    }

    [ComImport]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [Guid("0000010B-0000-0000-C000-000000000046")]
    private interface IPersistFile
    {
        [PreserveSig] int GetClassID(out Guid pClassID);
        [PreserveSig] int IsDirty();
        [PreserveSig] int Load([MarshalAs(UnmanagedType.LPWStr)] string pszFileName, uint dwMode);
        [PreserveSig] int Save([MarshalAs(UnmanagedType.LPWStr)] string pszFileName, bool fRemember);
        [PreserveSig] int SaveCompleted([MarshalAs(UnmanagedType.LPWStr)] string pszFileName);
        [PreserveSig] int GetCurFile([MarshalAs(UnmanagedType.LPWStr)] out string ppszFileName);
    }
}
