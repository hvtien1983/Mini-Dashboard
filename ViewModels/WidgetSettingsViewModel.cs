using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MiniDashboard.Core.Settings;

namespace MiniDashboard.ViewModels;

/// <summary>Nội dung cửa sổ cài đặt của một widget, dựng từ các input widget đã đăng ký. Đổi là áp dụng ngay.</summary>
public sealed partial class WidgetSettingsViewModel : ObservableObject, IDisposable
{
    private readonly WidgetSettings _settings;

    public WidgetSettingsViewModel(string title, WidgetSettings settings)
    {
        Title = title;
        _settings = settings;
        Inputs = [.. settings.Inputs.Where(i => !i.IsHidden).Select(i => WidgetInputViewModel.For(i, settings))];
        settings.Changed += OnChanged;
    }

    public string Title { get; }
    public IReadOnlyList<WidgetInputViewModel> Inputs { get; }

    [RelayCommand]
    private void Reset()
    {
        _settings.ResetVisible();
        foreach (var input in Inputs) input.Refresh();
    }

    // Widget cũng có thể tự đổi giá trị (vd nút 🕒 của đồng hồ) khi cửa sổ đang mở
    private void OnChanged(string name) => Inputs.FirstOrDefault(i => i.Name == name)?.Refresh();

    public void Dispose() => _settings.Changed -= OnChanged;
}

/// <summary>Một dòng trong cửa sổ cài đặt. Thêm kiểu input mới: thêm lớp con ở đây và DataTemplate trong WidgetSettingsWindow.</summary>
public abstract class WidgetInputViewModel(WidgetInput input, WidgetSettings settings) : ObservableObject
{
    protected WidgetInput Input { get; } = input;
    protected WidgetSettings Settings { get; } = settings;

    public string Name => Input.Name;
    public string Desc => Input.Desc;
    public string Hint => Input.Hint;

    public static WidgetInputViewModel For(WidgetInput input, WidgetSettings settings) => input.Type switch
    {
        WidgetInputType.Number => new NumberInputViewModel(input, settings),
        WidgetInputType.YesNo => new YesNoInputViewModel(input, settings),
        WidgetInputType.List => new ListInputViewModel(input, settings),
        WidgetInputType.Color => new ColorInputViewModel(input, settings),
        _ => new TextInputViewModel(input, settings)
    };

    /// <summary>Đọc lại giá trị đang lưu; cũng dùng để trả ô nhập về giá trị cũ khi gõ sai.</summary>
    public void Refresh() => OnPropertyChanged(string.Empty);

    protected void Save(object? value)
    {
        if (value is not null) Settings.Set(Name, value);
        Refresh();
    }
}

public sealed class TextInputViewModel(WidgetInput input, WidgetSettings settings) : WidgetInputViewModel(input, settings)
{
    public string Value { get => Settings.GetText(Name); set => Save(value); }
}

public sealed class NumberInputViewModel(WidgetInput input, WidgetSettings settings) : WidgetInputViewModel(input, settings)
{
    public string Unit => Input.Unit;
    public double Min => HasRange ? Input.Min : double.MinValue;
    public double Max => HasRange ? Input.Max : double.MaxValue;
    public double Step => Input.Step > 0 ? Input.Step : 1;
    public bool HasRange => double.IsFinite(Input.Min) && double.IsFinite(Input.Max);

    public double Value { get => Settings.GetNumber(Name); set => Save(value); }

    public string Text
    {
        get => Value.ToString("0.##########", CultureInfo.InvariantCulture);
        set => Save(value?.Trim().Replace(',', '.'));   // người Việt hay gõ dấu phẩy thập phân
    }
}

public sealed class YesNoInputViewModel(WidgetInput input, WidgetSettings settings) : WidgetInputViewModel(input, settings)
{
    public bool Value { get => Settings.GetBool(Name); set => Save(value); }
}

public sealed class ListInputViewModel(WidgetInput input, WidgetSettings settings) : WidgetInputViewModel(input, settings)
{
    public IReadOnlyList<WidgetOption> Options => Input.Options;
    public string? Value { get => Settings.GetText(Name); set => Save(value); }
}

public sealed partial class ColorInputViewModel(WidgetInput input, WidgetSettings settings) : WidgetInputViewModel(input, settings)
{
    public static IReadOnlyList<string> Palette { get; } =
    [
        "#FFFFFF", "#9CA3AF", "#1F2937", "#EF4444", "#F97316", "#EAB308",
        "#22C55E", "#14B8A6", "#38BDF8", "#3B82F6", "#8B5CF6", "#EC4899",
    ];

    public string Value { get => Settings.GetText(Name); set => Save(value); }

    [RelayCommand]
    private void Pick(string color) => Value = color;
}
