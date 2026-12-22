using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Vivo.Core;

public static class VideoCatalog
{
    public static readonly HashSet<string> Extensions = new(StringComparer.OrdinalIgnoreCase)
        { ".mp4", ".mkv", ".webm", ".mov", ".avi", ".wmv", ".m4v", ".gif" };

    public static string OpenFilter =>
        "Videos|" + string.Join(";", Extensions.Select(e => "*" + e)) + "|Todos los archivos|*.*";

    public static bool IsVideo(string path) => Extensions.Contains(Path.GetExtension(path));

    public static List<string> ListFolder(string folder) =>
        !Directory.Exists(folder)
            ? new List<string>()
            : Directory.EnumerateFiles(folder).Where(IsVideo).OrderBy(f => f, StringComparer.OrdinalIgnoreCase).ToList();

    public static string Describe(string path)
    {
        var ext = Path.GetExtension(path).TrimStart('.').ToUpperInvariant();
        var mb = new FileInfo(path).Length / 1048576.0;
        return $"{ext} · {mb:0.#} MB";
    }

    /// <summary>Miniatura del shell de Windows (fotograma del video). Null si no hay proveedor para el formato.</summary>
    public static BitmapSource? Thumbnail(string path)
    {
        var iid = typeof(IShellItemImageFactory).GUID;
        if (SHCreateItemFromParsingName(path, IntPtr.Zero, ref iid, out var factory) != 0) return null;
        try
        {
            const int THUMBNAILONLY = 0x8;
            if (factory.GetImage(new SIZE { cx = 480, cy = 270 }, THUMBNAILONLY, out var hbm) != 0) return null;
            var bmp = Imaging.CreateBitmapSourceFromHBitmap(hbm, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            DeleteObject(hbm);
            bmp.Freeze();
            return bmp;
        }
        finally { Marshal.ReleaseComObject(factory); }
    }

    [StructLayout(LayoutKind.Sequential)]
    struct SIZE { public int cx, cy; }

    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItemImageFactory
    {
        [PreserveSig] int GetImage(SIZE size, int flags, out IntPtr hbitmap);
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    static extern int SHCreateItemFromParsingName(string path, IntPtr pbc, ref Guid riid, out IShellItemImageFactory factory);

    [DllImport("gdi32.dll")]
    static extern bool DeleteObject(IntPtr obj);
}
