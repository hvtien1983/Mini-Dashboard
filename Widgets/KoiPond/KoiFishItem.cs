using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;

namespace MiniDashboard.Widgets.KoiPond;

public sealed partial class KoiFishItem : ObservableObject
{
    private readonly BitmapSource? _sourceSheet;
    private readonly int _columns;
    private readonly int _rows;
    private readonly int _totalFrames;

    public KoiFishItem(
        string name,
        BitmapSource? sourceSheet,
        int columns,
        int rows,
        double x,
        double y,
        double speed,
        int directionX,
        int initialFrameIndex = 0)
    {
        Name = name;
        _sourceSheet = sourceSheet;
        _columns = Math.Max(1, columns);
        _rows = Math.Max(1, rows);
        _totalFrames = _columns * _rows;

        _x = x;
        _y = y;
        Speed = speed;
        _directionX = directionX == 0 ? 1 : directionX;
        _frameIndex = Math.Clamp(initialFrameIndex, 0, Math.Max(0, _totalFrames - 1));

        UpdateCurrentFrameImage();
    }

    public string Name { get; }
    public double Speed { get; set; }

    [ObservableProperty]
    private double _x;

    [ObservableProperty]
    private double _y;

    [ObservableProperty]
    private int _directionX = 1;

    [ObservableProperty]
    private int _frameIndex;

    [ObservableProperty]
    private bool _isTurning;

    [ObservableProperty]
    private ImageSource? _currentFrameImage;

    public double SwimPhase { get; set; }
    public double FrameTimer { get; set; }
    public double TurnTimer { get; set; }

    partial void OnFrameIndexChanged(int value)
    {
        UpdateCurrentFrameImage();
    }

    private void UpdateCurrentFrameImage()
    {
        if (_sourceSheet is null || _sourceSheet.PixelWidth <= 0 || _sourceSheet.PixelHeight <= 0)
        {
            CurrentFrameImage = null;
            return;
        }

        int frameW = Math.Max(1, _sourceSheet.PixelWidth / _columns);
        int frameH = Math.Max(1, _sourceSheet.PixelHeight / _rows);

        int clampedIndex = Math.Clamp(FrameIndex, 0, _totalFrames - 1);
        int col = clampedIndex % _columns;
        int row = clampedIndex / _columns;

        int px = Math.Clamp(col * frameW, 0, Math.Max(0, _sourceSheet.PixelWidth - 1));
        int py = Math.Clamp(row * frameH, 0, Math.Max(0, _sourceSheet.PixelHeight - 1));
        int w = Math.Min(frameW, _sourceSheet.PixelWidth - px);
        int h = Math.Min(frameH, _sourceSheet.PixelHeight - py);

        if (w <= 0 || h <= 0)
        {
            CurrentFrameImage = null;
            return;
        }

        var cropped = new CroppedBitmap(_sourceSheet, new Int32Rect(px, py, w, h));
        
        CurrentFrameImage = cropped;
    }
}