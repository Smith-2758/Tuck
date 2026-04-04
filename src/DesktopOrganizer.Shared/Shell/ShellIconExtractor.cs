using System.Drawing;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace DesktopOrganizer.Shared.Shell;

[SupportedOSPlatform("windows")]
public static class ShellIconExtractor
{
    private const uint ShgfiSysIconIndex = 0x00004000;
    private const int ShilExtraLarge = 0x2;
    private const int ShilJumbo = 0x4;
    private const uint IldTransparent = 0x00000001;
    private static readonly Guid ImageListGuid = new("46EB5926-582E-4017-9FDF-E8998DAA0950");

    public static Icon? ExtractLargeIcon(string? path, int? resourceIndex = null)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        var expandedPath = Path.GetFullPath(Environment.ExpandEnvironmentVariables(path));
        if (!File.Exists(expandedPath) && !Directory.Exists(expandedPath))
        {
            return null;
        }

        if (resourceIndex is int index)
        {
            var extractedResourceIcon = ExtractResourceIcon(expandedPath, index);
            if (extractedResourceIcon is not null)
            {
                return extractedResourceIcon;
            }
        }

        return ExtractShellImageListIcon(expandedPath, ShilJumbo)
            ?? ExtractShellImageListIcon(expandedPath, ShilExtraLarge);
    }

    private static Icon? ExtractResourceIcon(string path, int index)
    {
        IntPtr largeIconHandle = IntPtr.Zero;

        try
        {
            var extractedCount = ExtractIconEx(path, index, out largeIconHandle, out _, 1);
            if (extractedCount <= 0 || largeIconHandle == IntPtr.Zero)
            {
                return null;
            }

            using var sourceIcon = Icon.FromHandle(largeIconHandle);
            return (Icon)sourceIcon.Clone();
        }
        finally
        {
            if (largeIconHandle != IntPtr.Zero)
            {
                DestroyIcon(largeIconHandle);
            }
        }
    }

    private static Icon? ExtractShellImageListIcon(string path, int imageListKind)
    {
        var shellFileInfo = new SHFILEINFO();
        var result = SHGetFileInfo(path, 0, ref shellFileInfo, (uint)Marshal.SizeOf<SHFILEINFO>(), ShgfiSysIconIndex);
        if (result == IntPtr.Zero)
        {
            return null;
        }

        IImageList? imageList = null;
        IntPtr iconHandle = IntPtr.Zero;

        try
        {
            var imageListResult = SHGetImageList(imageListKind, in ImageListGuid, out imageList);
            if (imageListResult != 0 || imageList is null)
            {
                return null;
            }

            var getIconResult = imageList.GetIcon(shellFileInfo.IconIndex, IldTransparent, out iconHandle);
            if (getIconResult != 0 || iconHandle == IntPtr.Zero)
            {
                return null;
            }

            using var sourceIcon = Icon.FromHandle(iconHandle);
            return (Icon)sourceIcon.Clone();
        }
        finally
        {
            if (iconHandle != IntPtr.Zero)
            {
                DestroyIcon(iconHandle);
            }

            if (imageList is not null && Marshal.IsComObject(imageList))
            {
                Marshal.ReleaseComObject(imageList);
            }
        }
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr SHGetFileInfo(string pszPath, uint dwFileAttributes, ref SHFILEINFO psfi, uint cbFileInfo, uint uFlags);

    [DllImport("shell32.dll")]
    private static extern int SHGetImageList(int iImageList, in Guid riid, [MarshalAs(UnmanagedType.Interface)] out IImageList? ppv);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int ExtractIconEx(string lpszFile, int nIconIndex, out IntPtr phiconLarge, out IntPtr phiconSmall, int nIcons);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyIcon(IntPtr hIcon);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct SHFILEINFO
    {
        public IntPtr IconHandle;
        public int IconIndex;
        public uint Attributes;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string DisplayName;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
        public string TypeName;
    }

    [ComImport]
    [Guid("46EB5926-582E-4017-9FDF-E8998DAA0950")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IImageList
    {
        [PreserveSig] int Add(IntPtr hbmImage, IntPtr hbmMask, out int pi);
        [PreserveSig] int ReplaceIcon(int i, IntPtr hicon, out int pi);
        [PreserveSig] int SetOverlayImage(int iImage, int iOverlay);
        [PreserveSig] int Replace(int i, IntPtr hbmImage, IntPtr hbmMask);
        [PreserveSig] int AddMasked(IntPtr hbmImage, uint crMask, out int pi);
        [PreserveSig] int Draw(ref IMAGELISTDRAWPARAMS pimldp);
        [PreserveSig] int Remove(int i);
        [PreserveSig] int GetIcon(int i, uint flags, out IntPtr picon);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct IMAGELISTDRAWPARAMS
    {
        public int cbSize;
        public IntPtr himl;
        public int i;
        public IntPtr hdcDst;
        public int x;
        public int y;
        public int cx;
        public int cy;
        public int xBitmap;
        public int yBitmap;
        public uint rgbBk;
        public uint rgbFg;
        public uint fStyle;
        public uint dwRop;
        public uint fState;
        public uint frame;
        public uint crEffect;
    }
}
