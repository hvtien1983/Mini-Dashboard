using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MiniDashboard.Widgets.Launcher;

public interface ILauncherShell
{
    Task<Shortcut?> ResolveAsync(string path, CancellationToken token);
    Task<IReadOnlyList<InstalledApp>> AppsAsync(CancellationToken token);
    Task<BitmapSource?> IconAsync(string path, int pixels, CancellationToken token);
}

public sealed class ShellInterop : ILauncherShell, IDisposable
{
    private readonly LauncherSta _sta = new("Launcher.Shell");

    public void Dispose() => _sta.Dispose();

    public Task<Shortcut?> ResolveAsync(string path, CancellationToken token)
        => _sta.RunAsync(() => ReadShortcut(path), token);

    public Task<IReadOnlyList<InstalledApp>> AppsAsync(CancellationToken token)
        => _sta.RunAsync(() => ReadApps(token), token);

    public Task<BitmapSource?> IconAsync(string path, int pixels, CancellationToken token)
        => _sta.RunAsync(() => ReadIcon(path, pixels), token);

    private static Shortcut? ReadShortcut(string path)
    {
        object? instance = null;
        try
        {
            instance = new ShellLink();
            ((IPersistFile)instance).Load(path, 0);
            var link = (IShellLinkW)instance;
            var target = new StringBuilder(32768);
            var args = new StringBuilder(32768);
            var folder = new StringBuilder(32768);
            // SLGP_RAWPATH, không Resolve với giao diện tìm lại file.
            if (link.GetPath(target, target.Capacity, 0, 4) != 0 ||
                link.GetArguments(args, args.Capacity) < 0 ||
                link.GetWorkingDirectory(folder, folder.Capacity) < 0) return null;
            var file = Environment.ExpandEnvironmentVariables(target.ToString());
            return Path.Exists(file)
                ? new Shortcut(file, args.ToString(), Environment.ExpandEnvironmentVariables(folder.ToString()))
                : null;
        }
        catch (Exception) { return null; }
        finally { Release(instance); } // IPersistFile và IShellLinkW dùng chung một RCW
    }

    private static IReadOnlyList<InstalledApp> ReadApps(CancellationToken token)
    {
        object? folder = null;
        IEnumShellItems? items = null;
        List<InstalledApp> apps = [];
        try
        {
            var handler = new Guid("94F60519-2850-4924-AA5A-D15E84868039"); // BHID_EnumItems
            Marshal.ThrowExceptionForHR(SHCreateItemFromParsingName("shell:AppsFolder", 0,
                typeof(IShellItem).GUID, out folder));
            Marshal.ThrowExceptionForHR(((IShellItem)folder).BindToHandler(0, handler,
                typeof(IEnumShellItems).GUID, out items));
            while (true)
            {
                token.ThrowIfCancellationRequested();
                IShellItem? child = null;
                try
                {
                    int hr = items.Next(1, out child, out uint fetched);
                    Marshal.ThrowExceptionForHR(hr);
                    if (hr != 0 || fetched != 1 || child is null) break;
                    var name = DisplayName(child, 0);          // SIGDN_NORMALDISPLAY
                    var id = DisplayName(child, 0x80018001);  // SIGDN_PARENTRELATIVEPARSING
                    if (!string.IsNullOrWhiteSpace(name) && !string.IsNullOrWhiteSpace(id))
                        apps.Add(new InstalledApp(name, id));
                }
                finally { Release(child); }
            }
        }
        finally
        {
            Release(items);
            Release(folder);
        }
        return apps.OrderBy(a => a.Name, StringComparer.CurrentCultureIgnoreCase).ToArray();
    }

    private static string? DisplayName(IShellItem item, uint format)
    {
        nint text = 0;
        try { return item.GetDisplayName(format, out text) == 0 ? Marshal.PtrToStringUni(text) : null; }
        finally { Marshal.FreeCoTaskMem(text); }
    }

    private static BitmapSource? ReadIcon(string path, int pixels)
    {
        object? factory = null;
        nint bitmap = 0;
        try
        {
            if (SHCreateItemFromParsingName(path, 0, typeof(IShellItemImageFactory).GUID, out factory) != 0)
                return null;
            // SIIGBF_ICONONLY | SIIGBF_BIGGERSIZEOK
            if (((IShellItemImageFactory)factory).GetImage(new Size(pixels, pixels), 5, out bitmap) != 0
                || bitmap == 0) return null;
            return CopyPixels(bitmap);
        }
        catch (Exception) { return null; }
        finally
        {
            if (bitmap != 0) DeleteObject(bitmap);
            Release(factory);
        }
    }

    private static BitmapSource? CopyPixels(nint bitmap)
    {
        if (GetObjectW(bitmap, Marshal.SizeOf<Bitmap>(), out var bmp) == 0) return null;
        int width = bmp.Width, height = Math.Abs(bmp.Height);
        if (width is <= 0 or > 4096 || height is <= 0 or > 4096) return null;
        int stride = width * 4;
        var buffer = new byte[stride * height];
        var header = new BitmapInfoHeader
        {
            Size = (uint)Marshal.SizeOf<BitmapInfoHeader>(), Width = width,
            Height = -height, // GetDIBits xuất hàng trên cùng trước, kể cả bitmap nguồn bottom-up
            Planes = 1, BitCount = 32
        };
        var dc = CreateCompatibleDC(0);
        if (dc == 0) return null;
        try
        {
            if (GetDIBits(dc, bitmap, 0, (uint)height, buffer, ref header, 0) != height) return null;
        }
        finally { DeleteDC(dc); }

        // Một số nguồn trả BGRA thẳng, số khác đã nhân alpha. Tránh nhân hai lần.
        bool alpha = false, straight = false;
        for (int i = 0; i < buffer.Length; i += 4)
        {
            byte a = buffer[i + 3];
            alpha |= a != 0;
            straight |= a is > 0 and < 255 && (buffer[i] > a || buffer[i + 1] > a || buffer[i + 2] > a);
        }
        if (alpha)
        {
            for (int i = 0; i < buffer.Length; i += 4)
            {
                int a = buffer[i + 3];
                if (a == 255 || (!straight && a != 0)) continue;
                for (int c = 0; c < 3; c++) buffer[i + c] = (byte)((buffer[i + c] * a + 127) / 255);
            }
        }
        var image = BitmapSource.Create(width, height, 96, 96,
            alpha ? PixelFormats.Pbgra32 : PixelFormats.Bgr32, null, buffer, stride);
        image.Freeze();
        return image;
    }

    private static void Release(object? instance)
    {
        if (instance is not null && Marshal.IsComObject(instance)) Marshal.ReleaseComObject(instance);
    }

    [ComImport, Guid("00021401-0000-0000-C000-000000000046")]
    private class ShellLink { }

    // Khai báo các slot từ đầu vtable đến hết phương thức cuối cùng cần gọi.
    [ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellLinkW
    {
        [PreserveSig] int GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder path, int count, nint data, uint flags);
        [PreserveSig] int GetIDList(out nint pidl);
        [PreserveSig] int SetIDList(nint pidl);
        [PreserveSig] int GetDescription(nint text, int count);
        [PreserveSig] int SetDescription(nint text);
        [PreserveSig] int GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder path, int count);
        [PreserveSig] int SetWorkingDirectory(nint path);
        [PreserveSig] int GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder args, int count);
    }

    [ComImport, Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItem
    {
        [PreserveSig] int BindToHandler(nint context, in Guid handler, in Guid iid, out IEnumShellItems items);
        [PreserveSig] int GetParent(out IShellItem parent);
        [PreserveSig] int GetDisplayName(uint format, out nint name);
    }

    [ComImport, Guid("70629033-E363-4A28-A567-0DB78006E6D7"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IEnumShellItems
    {
        [PreserveSig] int Next(uint count, out IShellItem child, out uint fetched);
    }

    [ComImport, Guid("BCC18B79-BA16-442F-80C4-8A59C30C463B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItemImageFactory
    {
        [PreserveSig] int GetImage(Size size, uint flags, out nint bitmap);
    }

    [StructLayout(LayoutKind.Sequential)]
    private readonly struct Size(int width, int height)
    {
        public readonly int Width = width;
        public readonly int Height = height;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Bitmap
    {
        public int Type, Width, Height, WidthBytes;
        public ushort Planes, BitsPixel;
        public nint Bits;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BitmapInfoHeader
    {
        public uint Size;
        public int Width, Height;
        public ushort Planes, BitCount;
        public uint Compression, SizeImage;
        public int XPelsPerMeter, YPelsPerMeter;
        public uint ClrUsed, ClrImportant;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int SHCreateItemFromParsingName(string path, nint context, in Guid iid,
        [MarshalAs(UnmanagedType.Interface)] out object item);
    [DllImport("gdi32.dll", ExactSpelling = true)]
    private static extern int GetObjectW(nint bitmap, int size, out Bitmap info);
    [DllImport("gdi32.dll")]
    private static extern nint CreateCompatibleDC(nint dc);
    [DllImport("gdi32.dll")]
    private static extern int GetDIBits(nint dc, nint bitmap, uint first, uint count,
        [Out] byte[] buffer, ref BitmapInfoHeader info, uint usage);
    [DllImport("gdi32.dll")]
    private static extern bool DeleteDC(nint dc);
    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(nint obj);
}
