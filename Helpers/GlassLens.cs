using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MiniDashboard.Helpers;

internal sealed class GlassLens
{
    public const double OuterRadius = 25;  // độ bo của góc ngoài
    private const double Bezel = 28;       // bề rộng mép cong
    private const double Strength = 60;    // độ bẻ hình
    private const float Saturation = 1.35f;

    private BitmapSource? _source;
    private byte[] _src = [];
    private int _sw, _sh;

    private (int W, int H, double Dpi) _key;
    private float[] _dx = [], _dy = [], _light = [];
    private byte[] _out = [];
    private WriteableBitmap? _bitmap;

    public ImageSource Render(BitmapSource source, int left, int top, int width, int height, double dpi, double k)
    {
        if (!ReferenceEquals(source, _source))
        {
            _source = source;
            _sw = source.PixelWidth;
            _sh = source.PixelHeight;
            _src = new byte[_sw * _sh * 4];
            source.CopyPixels(_src, _sw * 4, 0);
        }
        if (_key != (width, height, dpi)) Build(width, height, dpi);

        Parallel.For(0, height, y =>
        {
            for (int x = 0; x < width; x++)
            {
                int i = y * width + x, o = i * 4;
                float dx = _dx[i], dy = _dy[i];

                // tách nhẹ 3 kênh màu ở mép cho giống lăng kính
                float b = Sample(0, (left + x + dx * 0.88f) * (float)k, (top + y + dy * 0.88f) * (float)k);
                float g = Sample(1, (left + x + dx) * (float)k, (top + y + dy) * (float)k);
                float r = Sample(2, (left + x + dx * 1.12f) * (float)k, (top + y + dy * 1.12f) * (float)k);

                float lum = 0.114f * b + 0.587f * g + 0.299f * r;
                _out[o] = Clamp(lum + (b - lum) * Saturation + _light[i]);
                _out[o + 1] = Clamp(lum + (g - lum) * Saturation + _light[i]);
                _out[o + 2] = Clamp(lum + (r - lum) * Saturation + _light[i]);
                _out[o + 3] = 255;
            }
        });

        _bitmap!.WritePixels(new Int32Rect(0, 0, width, height), _out, width * 4, 0);
        return _bitmap;
    }

    // Tính sẵn độ lệch và ánh sáng cho từng điểm, chỉ làm lại khi đổi cỡ
    private void Build(int w, int h, double dpi)
    {
        _key = (w, h, dpi);
        _dx = new float[w * h];
        _dy = new float[w * h];
        _light = new float[w * h];
        _out = new byte[w * h * 4];
        _bitmap = new WriteableBitmap(w, h, 96, 96, PixelFormats.Bgra32, null);

        double radius = OuterRadius * dpi;
        double bezel = Math.Min(Bezel * dpi, Math.Min(w, h) / 3.0);
        double soft = Math.Max(radius, bezel);

        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            double cx = x + 0.5 - w / 2.0, cy = y + 0.5 - h / 2.0;

            // khoảng cách từ điểm đến mép hình chữ nhật bo góc
            double qx = Math.Abs(cx) - (w / 2.0 - radius), qy = Math.Abs(cy) - (h / 2.0 - radius);
            double ox = Math.Max(qx, 0), oy = Math.Max(qy, 0);
            double depth = radius - Math.Sqrt(ox * ox + oy * oy) - Math.Min(Math.Max(qx, qy), 0);

            // hướng pháp tuyến ra ngoài
            double px = Math.Abs(cx) - (w / 2.0 - soft), py = Math.Abs(cy) - (h / 2.0 - soft);
            double nx, ny;
            if (px > 0 && py > 0)
            {
                double len = Math.Sqrt(px * px + py * py);
                nx = px / len; ny = py / len;
            }
            else if (px > py) { nx = 1; ny = 0; }
            else { nx = 0; ny = 1; }
            nx *= Math.Sign(cx);
            ny *= Math.Sign(cy);

            double t = Math.Clamp(1 - depth / bezel, 0, 1);
            double bend = t * t * Strength * dpi;
            double rim = Math.Max(0, 1 - depth / (2.5 * dpi));
            double facing = (-nx - ny) * 0.707;   // nguồn sáng từ góc trên trái

            int i = y * w + x;
            _dx[i] = (float)(-nx * bend);
            _dy[i] = (float)(-ny * bend);
            _light[i] = (float)(rim * (25 + 110 * facing * facing) + t * t * Math.Max(0, facing) * 35);
        }
    }

    private float Sample(int channel, float fx, float fy)
    {
        fx = Math.Clamp(fx, 0, _sw - 1.001f);
        fy = Math.Clamp(fy, 0, _sh - 1.001f);
        int x = (int)fx, y = (int)fy;
        float ax = fx - x, ay = fy - y;
        int p = (y * _sw + x) * 4 + channel, q = p + _sw * 4;
        float upper = _src[p] + (_src[p + 4] - _src[p]) * ax;
        float lower = _src[q] + (_src[q + 4] - _src[q]) * ax;
        return upper + (lower - upper) * ay;
    }

    private static byte Clamp(float v) => (byte)Math.Clamp(v, 0f, 255f);
}