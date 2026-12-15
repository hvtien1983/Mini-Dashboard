namespace MiniDashboard.Widgets.KoiPond;

public sealed class KoiPondSettings
{
    public int FishCount { get; set; } = 3;
    public double SwimSpeed { get; set; } = 38.0;

    // Lưới 8 cột x 3 hàng trên mỗi ảnh
    public int Columns { get; set; } = 8;
    public int Rows { get; set; } = 3;

    public int SwimStartIndex { get; set; } = 0;
    public int SwimFrameCount { get; set; } = 6;
    public int TurnStartIndex { get; set; } = 8;
    public int TurnFrameCount { get; set; } = 8;

    public bool RemoveWhiteBackground { get; set; } = true;

    public string BlackKoiSheetUri { get; set; } = "pack://application:,,,/Widgets/KoiPond/Assets/koi_black.png";
    public string GoldKoiSheetUri { get; set; } = "pack://application:,,,/Widgets/KoiPond/Assets/koi_gold.png";
    public string RedKoiSheetUri { get; set; } = "pack://application:,,,/Widgets/KoiPond/Assets/koi_red.png";

    public int MoodHappiness { get; set; } = 80;
}