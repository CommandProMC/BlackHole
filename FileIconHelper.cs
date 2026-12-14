using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace BlackHole;
public static partial class FileIconHelper
{
    [LibraryImport("shell32.dll", EntryPoint = "SHGetFileInfoW")]
    private static partial IntPtr SHGetFileInfo(
        [MarshalAs(UnmanagedType.BStr)] string pszPath,
        uint dwFileAttributes,
        ref SHFILEINFO psfi,
        uint cbFileInfo,
        uint uFlags);

    [LibraryImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DestroyIcon(IntPtr hIcon);

    [LibraryImport("shell32.dll")]
    private static partial int SHGetImageList(
        int iImageList,
        in Guid riid,
        out IImageList ppv);

    private const uint SHGFI_SYSICONINDEX = 0x000004000;
    private const uint SHGFI_USEFILEATTRIBUTES = 0x000000010;
    private const uint FILE_ATTRIBUTE_NORMAL = 0x00000080;
    private const uint ILD_TRANSPARENT = 0x00000001;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal unsafe struct SHFILEINFO
    {
        public IntPtr hIcon;
        public int iIcon;
        public uint dwAttributes;
        public fixed char szDisplayName[260];
        public fixed char szTypeName[80];
    }

    [GeneratedComInterface]
    [Guid("46EB5926-582E-4017-9FDF-E8998DAA0950")]
    internal partial interface IImageList
    {
        [PreserveSig]
        int Add(IntPtr hbmImage, IntPtr hbmMask, out int pi);

        [PreserveSig]
        int ReplaceIcon(int i, IntPtr hicon, out int pi);

        [PreserveSig] 
        int SetOverlayImage(int iImage, int iOverlay);

        [PreserveSig]
        int Replace(int i, IntPtr hbmImage, IntPtr hbmMask);

        [PreserveSig] 
        int AddMasked(IntPtr hbmImage, uint crMask, out int pi);

        [PreserveSig]
        int Draw(IntPtr pimldp);

        [PreserveSig] 
        int Remove(int i);

        [PreserveSig]
        int GetIcon(int i, uint flags, out IntPtr picon);
    }

    public static ImageSource GetFileIcon(string filePath)
    {
        SHFILEINFO shinfo = new SHFILEINFO();
        uint flags = SHGFI_SYSICONINDEX;
        uint attributes = 0;

        SHGetFileInfo(filePath, 0, ref shinfo, (uint)Marshal.SizeOf(shinfo), flags);

        SHGetImageList(0x4, new Guid("46EB5926-582E-4017-9FDF-E8998DAA0950"), out var imageList);

        imageList.GetIcon(shinfo.iIcon, ILD_TRANSPARENT, out var hIcon);

        try
        {
            ImageSource imageSource = Imaging.CreateBitmapSourceFromHIcon(
                hIcon,
                Int32Rect.Empty,
                BitmapSizeOptions.FromEmptyOptions());

            return imageSource;
        }
        finally
        {
            DestroyIcon(shinfo.hIcon);
        }
    }
}