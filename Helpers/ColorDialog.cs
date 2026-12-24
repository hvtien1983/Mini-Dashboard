using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace MiniDashboard.Helpers;

/// <summary>Bảng chọn màu có sẵn của Windows (comdlg32), để không phải kéo WinForms vào dự án.</summary>
public static class ColorDialog
{
    private const int CC_RGBINIT = 0x1, CC_FULLOPEN = 0x2, CC_ANYCOLOR = 0x100;
    private static readonly int[] CustomColors = [.. Enumerable.Repeat(0xFFFFFF, 16)];

    /// <summary>Trả về #RRGGBB, hoặc null nếu người dùng bấm Huỷ.</summary>
    public static string? Show(Window owner, string current)
    {
        var color = ColorConverter.ConvertFromString(current) is Color c ? c : Colors.White;
        var custom = GCHandle.Alloc(CustomColors, GCHandleType.Pinned);
        try
        {
            var dialog = new CHOOSECOLOR
            {
                lStructSize = Marshal.SizeOf<CHOOSECOLOR>(),
                hwndOwner = new WindowInteropHelper(owner).Handle,
                rgbResult = color.R | color.G << 8 | color.B << 16,
                lpCustColors = custom.AddrOfPinnedObject(),
                Flags = CC_RGBINIT | CC_FULLOPEN | CC_ANYCOLOR
            };
            if (!ChooseColor(ref dialog)) return null;
            int rgb = dialog.rgbResult;
            return $"#{rgb & 0xFF:X2}{rgb >> 8 & 0xFF:X2}{rgb >> 16 & 0xFF:X2}";
        }
        finally { custom.Free(); }
    }

    [DllImport("comdlg32.dll", EntryPoint = "ChooseColorW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ChooseColor(ref CHOOSECOLOR dialog);

    [StructLayout(LayoutKind.Sequential)]
    private struct CHOOSECOLOR
    {
        public int lStructSize;
        public IntPtr hwndOwner;
        public IntPtr hInstance;
        public int rgbResult;
        public IntPtr lpCustColors;
        public int Flags;
        public IntPtr lCustData;
        public IntPtr lpfnHook;
        public IntPtr lpTemplateName;
    }
}
