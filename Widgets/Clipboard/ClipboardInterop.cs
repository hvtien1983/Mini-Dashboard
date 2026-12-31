using System.Runtime.InteropServices;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("ClipboardCheck")]

namespace MiniDashboard.Widgets.ClipboardHistory;

internal static class ClipboardInterop
{
    internal const uint TextFormat = 13, Files = 15, Dib = 8, DibV5 = 17;
    internal const uint Update = 0x031D, Wake = 0x8001, Resume = 0x8002;
    internal delegate nint WndProc(nint hwnd, uint msg, nuint w, nint l);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WindowClass
    {
        public uint Size, Style;
        public WndProc Procedure;
        public int ClassExtra, WindowExtra;
        public nint Instance, Icon, Cursor, Brush, Menu;
        public string Name;
        public nint SmallIcon;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct Message
    {
        public nint Window;
        public uint Id;
        public nuint W;
        public nint L;
        public uint Time;
        public int X, Y;
        public uint Private;
    }

    [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern nint GetModuleHandle(string? module);
    [DllImport("user32", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern ushort RegisterClassEx(ref WindowClass wc);
    [DllImport("user32", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool UnregisterClass(string name, nint instance);
    [DllImport("user32", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern nint CreateWindowEx(uint ex, string type, string title, uint style,
        int x, int y, int width, int height, nint parent, nint menu, nint instance, nint param);
    [DllImport("user32", SetLastError = true)]
    private static extern bool DestroyWindow(nint window);
    [DllImport("user32", CharSet = CharSet.Unicode, SetLastError = true)]
    internal static extern nint DefWindowProc(nint window, uint msg, nuint w, nint l);
    [DllImport("user32", CharSet = CharSet.Unicode, SetLastError = true)]
    internal static extern int GetMessage(out Message msg, nint window, uint min, uint max);
    [DllImport("user32", CharSet = CharSet.Unicode, SetLastError = true)]
    internal static extern nint DispatchMessage(ref Message msg);
    [DllImport("user32", CharSet = CharSet.Unicode, SetLastError = true)]
    internal static extern bool PostMessage(nint window, uint msg, nuint w, nint l);
    [DllImport("user32", SetLastError = true)]
    internal static extern bool AddClipboardFormatListener(nint window);
    [DllImport("user32", SetLastError = true)]
    internal static extern bool RemoveClipboardFormatListener(nint window);
    [DllImport("user32", CharSet = CharSet.Unicode, SetLastError = true)]
    internal static extern uint RegisterClipboardFormat(string name);
    [DllImport("user32", SetLastError = true)]
    internal static extern bool OpenClipboard(nint window);
    [DllImport("user32", SetLastError = true)]
    internal static extern bool CloseClipboard();
    [DllImport("user32", SetLastError = true)]
    internal static extern bool EmptyClipboard();
    [DllImport("user32", SetLastError = true)]
    internal static extern uint GetClipboardSequenceNumber();
    [DllImport("user32", SetLastError = true)]
    internal static extern bool IsClipboardFormatAvailable(uint format);
    [DllImport("user32", SetLastError = true)]
    internal static extern nint GetClipboardData(uint format);
    [DllImport("user32", SetLastError = true)]
    internal static extern nint SetClipboardData(uint format, nint handle);
    [DllImport("kernel32", SetLastError = true)]
    internal static extern nuint GlobalSize(nint handle);
    [DllImport("kernel32", SetLastError = true)]
    internal static extern nint GlobalLock(nint handle);
    [DllImport("kernel32", SetLastError = true)]
    internal static extern bool GlobalUnlock(nint handle);
    [DllImport("kernel32", SetLastError = true)]
    private static extern nint GlobalAlloc(uint flags, nuint size);
    [DllImport("kernel32", SetLastError = true)]
    private static extern nint GlobalFree(nint handle);

    internal sealed class MessageWindow : IDisposable
    {
        private readonly nint _module = GetModuleHandle(null);
        private readonly string _name = "MiniClipboard" + Guid.NewGuid().ToString("N");
        private readonly WndProc _procedure;
        public nint Handle { get; }

        public MessageWindow(WndProc procedure)
        {
            _procedure = procedure;
            WindowClass wc = new() { Size = (uint)Marshal.SizeOf<WindowClass>(), Instance = _module,
                Name = _name, Procedure = _procedure };
            if (RegisterClassEx(ref wc) == 0) throw new InvalidOperationException();
            Handle = CreateWindowEx(0, _name, "", 0, 0, 0, 0, 0, -3, 0, _module, 0);
            if (Handle == 0)
            {
                UnregisterClass(_name, _module);
                throw new InvalidOperationException();
            }
        }

        public void Dispose()
        {
            DestroyWindow(Handle);
            UnregisterClass(_name, _module);
            GC.KeepAlive(_procedure);
        }
    }

    /// <summary>Khối nhớ chờ đưa lên clipboard. Đưa được thì hệ thống giữ, không thì Dispose giải phóng.</summary>
    internal sealed class Block : IDisposable
    {
        private readonly uint _format;
        private nint _mem;

        public Block(uint format, byte[] bytes)
        {
            _format = format;
            _mem = GlobalAlloc(0x42, (nuint)bytes.Length);
            nint ptr = _mem == 0 ? 0 : GlobalLock(_mem);
            if (ptr == 0)
            {
                Dispose();
                throw new OutOfMemoryException();
            }
            Marshal.Copy(bytes, 0, ptr, bytes.Length);
            GlobalUnlock(_mem);
        }

        public bool Put()
        {
            if (_mem == 0 || SetClipboardData(_format, _mem) == 0) return false;
            _mem = 0;
            return true;
        }

        public void Dispose()
        {
            if (_mem != 0) GlobalFree(_mem);
            _mem = 0;
        }
    }

    internal static bool Put(uint format, byte[] bytes)
    {
        using var block = new Block(format, bytes);
        return block.Put();
    }
}
