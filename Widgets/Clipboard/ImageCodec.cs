using System.Buffers.Binary;
using System.IO;
using System.Numerics;
using System.Security.Cryptography;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MiniDashboard.Widgets.ClipboardHistory;

public static class ImageCodec
{
    private readonly record struct Layout(int Width, int Height, int Offset = 0, int Stride = 0,
        int Bits = 0, bool TopDown = false, int Palette = 0, uint R = 0, uint G = 0, uint B = 0, uint A = 0);

    private static uint U32(ReadOnlySpan<byte> bytes, int offset) =>
        BinaryPrimitives.ReadUInt32LittleEndian(bytes[offset..]);

    private static void Check(bool valid)
    {
        if (!valid) throw new InvalidDataException();
    }

    private static void Dimensions(long width, long height)
    {
        Check(width > 0 && height > 0);
        if (width > 40_000_000 / height) throw new OverflowException();
    }

    // Chỉ cần phần đầu HGLOBAL để xác minh trước khi sao chép.
    internal static int Length(ReadOnlySpan<byte> head, long size, bool png)
    {
        if (png)
        {
            PngHeader(head);
            if (size > 200_000_000) throw new OverflowException();
            return checked((int)size);
        }
        var d = DibHeader(head, size);
        return checked(d.Offset + d.Stride * d.Height);
    }

    private static Layout PngHeader(ReadOnlySpan<byte> data)
    {
        ReadOnlySpan<byte> signature = [137, 80, 78, 71, 13, 10, 26, 10, 0, 0, 0, 13, 73, 72, 68, 82];
        Check(data.Length >= 33 && data.StartsWith(signature));
        uint w = BinaryPrimitives.ReadUInt32BigEndian(data[16..]);
        uint h = BinaryPrimitives.ReadUInt32BigEndian(data[20..]);
        Dimensions(w, h);
        return new((int)w, (int)h);
    }

    private static Layout DibHeader(ReadOnlySpan<byte> data, long size)
    {
        Check(data.Length >= 40);
        int header = (int)U32(data, 0);
        Check(header is 40 or 108 or 124 && data.Length >= header);
        int w = (int)U32(data, 4), signedHeight = (int)U32(data, 8);
        long h = Math.Abs((long)signedHeight);
        Dimensions(w, h);
        int bits = BinaryPrimitives.ReadUInt16LittleEndian(data[14..]);
        Check(BinaryPrimitives.ReadUInt16LittleEndian(data[12..]) == 1 && bits is 1 or 4 or 8 or 16 or 24 or 32);
        uint compression = U32(data, 16);
        Check(compression == 0 || (compression is 3 or 6 && bits is 16 or 32));
        int palette = header;
        uint r = 0xFF0000, g = 0xFF00, b = 255, a = bits == 32 ? 0xFF000000u : 0;
        if (compression != 0)
        {
            if (header == 40) palette += compression == 6 ? 16 : 12;
            Check(data.Length >= palette);
            r = U32(data, 40);
            g = U32(data, 44);
            b = U32(data, 48);
            a = header > 40 || compression == 6 ? U32(data, 52) : 0;
            uint used = 0;
            foreach (uint mask in new[] { r, g, b, a })
            {
                if (mask == 0) continue;
                uint shifted = mask >> BitOperations.TrailingZeroCount(mask);
                Check((mask & used) == 0 && (bits == 32 || mask <= ushort.MaxValue)
                    && (shifted & unchecked(shifted + 1)) == 0);
                used |= mask;
            }
            Check(r != 0 && g != 0 && b != 0 && (compression != 6 || a != 0));
        }
        else if (bits == 16) (r, g, b) = (0x7C00u, 0x03E0u, 0x001Fu);

        long colors = U32(data, 32);
        if (bits <= 8 && colors == 0) colors = 1 << bits;
        Check(colors <= (bits <= 8 ? 1 << bits : 65536));
        long offset = palette + colors * 4;
        long stride = ((long)w * bits + 31) / 32 * 4;
        long length = stride * h;
        // Windows tự dựng DIBV5 thì chép lại ba mặt nạ màu ngay sau phần đầu; không bỏ qua thì ảnh lệch 3 điểm ảnh.
        if (header > 40 && compression == 3 && offset + length + 12 <= size && data.Length >= header + 12
            && U32(data, header) == r && U32(data, header + 4) == g && U32(data, header + 8) == b) offset += 12;
        // biSizeImage và ICC profile hay bị app khác khai sai, không cần tới: chỉ tin kích thước thật.
        Check(offset + length <= size);
        return new(w, (int)h, (int)offset, (int)stride, bits, signedHeight < 0, palette, r, g, b, a);
    }

    private static byte Channel(uint value, uint mask)
    {
        if (mask == 0) return 255;
        int shift = BitOperations.TrailingZeroCount(mask);
        uint max = mask >> shift;
        return (byte)((((value & mask) >> shift) * 255L + max / 2) / max);
    }

    private static byte[] ReadDib(byte[] data, Layout d)
    {
        var pixels = new byte[checked(d.Width * d.Height * 4)];
        int p = 0;
        for (int y = 0; y < d.Height; ++y)
        {
            int row = d.Offset + (d.TopDown ? y : d.Height - 1 - y) * d.Stride;
            for (int x = 0; x < d.Width; ++x)
            {
                int i = row + x * d.Bits / 8;
                if (d.Bits <= 8)
                {
                    int shift = 8 - d.Bits - (x * d.Bits % 8);
                    int color = (data[i] >> shift) & ((1 << d.Bits) - 1);
                    i = d.Palette + color * 4;
                    Check(i + 4 <= d.Offset);
                }
                if (d.Bits <= 8 || d.Bits == 24)
                {
                    pixels[p++] = data[i];
                    pixels[p++] = data[i + 1];
                    pixels[p++] = data[i + 2];
                    pixels[p++] = 255;
                }
                else
                {
                    uint v = d.Bits == 32 ? U32(data, i) : BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(i));
                    pixels[p++] = Channel(v, d.B);
                    pixels[p++] = Channel(v, d.G);
                    pixels[p++] = Channel(v, d.R);
                    pixels[p++] = Channel(v, d.A);
                }
            }
        }
        return pixels;
    }

    private static byte[] ReadPng(byte[] data, Layout d)
    {
        using var stream = new MemoryStream(data, false);
        var frame = new PngBitmapDecoder(stream, BitmapCreateOptions.IgnoreColorProfile,
            BitmapCacheOption.OnLoad).Frames[0];
        Check(frame.PixelWidth == d.Width && frame.PixelHeight == d.Height);
        var converted = new FormatConvertedBitmap(frame, PixelFormats.Bgra32, null, 0);
        var pixels = new byte[checked(d.Width * d.Height * 4)];
        converted.CopyPixels(pixels, d.Width * 4, 0);
        return pixels;
    }

    private static BitmapSource Thumbnail(BitmapSource image)
    {
        double scale = Math.Min(1, 240d / Math.Max(image.PixelWidth, image.PixelHeight));
        double w = Math.Max(1, Math.Floor(scale * image.PixelWidth)), h = Math.Max(1, Math.Floor(scale * image.PixelHeight));
        BitmapSource small = new FormatConvertedBitmap(new TransformedBitmap(image,
            new ScaleTransform(w / image.PixelWidth, h / image.PixelHeight)), PixelFormats.Bgra32, null, 0);
        // Chép điểm ảnh ra để không giữ ảnh gốc.
        var pixels = new byte[small.PixelWidth * small.PixelHeight * 4];
        small.CopyPixels(pixels, small.PixelWidth * 4, 0);
        var thumb = BitmapSource.Create(small.PixelWidth, small.PixelHeight, 96, 96, PixelFormats.Bgra32, null,
            pixels, small.PixelWidth * 4);
        thumb.Freeze();
        return thumb;
    }

    public static ClipImage Decode(byte[] bytes, bool png)
    {
        var d = png ? PngHeader(bytes) : DibHeader(bytes, bytes.Length);
        var pixels = png ? ReadPng(bytes, d) : ReadDib(bytes, d);
        bool transparent = true;
        for (int i = 3; i < pixels.Length; i += 4)
            if (pixels[i] != 0) { transparent = false; break; }
        if (transparent)
            for (int i = 3; i < pixels.Length; i += 4) pixels[i] = 255;

        using var stream = new MemoryStream();
        var bitmap = BitmapSource.Create(d.Width, d.Height, 96, 96, PixelFormats.Bgra32, null, pixels, d.Width * 4);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        encoder.Save(stream);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        hash.AppendData(BitConverter.GetBytes(d.Width));
        hash.AppendData(BitConverter.GetBytes(d.Height));
        hash.AppendData(pixels);
        return new()
        {
            Width = d.Width, Height = d.Height, Hash = Convert.ToHexString(hash.GetHashAndReset()),
            Bytes = checked((int)stream.Length), Png = stream.ToArray(), Thumbnail = Thumbnail(bitmap)
        };
    }

    internal static BitmapSource Preview(byte[] png)
    {
        var d = PngHeader(png);
        var pixels = ReadPng(png, d);
        return Thumbnail(BitmapSource.Create(d.Width, d.Height, 96, 96, PixelFormats.Bgra32, null, pixels, d.Width * 4));
    }

    public static byte[] ToDib(byte[] png)
    {
        var d = PngHeader(png);
        byte[] pixels = ReadPng(png, d);
        var data = new byte[40 + pixels.Length];
        BinaryPrimitives.WriteInt32LittleEndian(data, 40);
        BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(4), d.Width);
        BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(8), d.Height);
        data[12] = 1;
        data[14] = 32;
        BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(20), pixels.Length);
        // Từ dưới lên: nhiều app không đọc được DIB top-down trên clipboard.
        int stride = d.Width * 4;
        for (int y = 0; y < d.Height; ++y)
            Buffer.BlockCopy(pixels, y * stride, data, 40 + (d.Height - 1 - y) * stride, stride);
        return data;
    }
}
