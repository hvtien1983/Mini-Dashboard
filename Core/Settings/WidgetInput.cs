using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace MiniDashboard.Core.Settings;

public enum WidgetInputType { Text, Number, YesNo, List, Color }

/// <summary>Một lựa chọn của input kiểu List: Value để lưu, Label để hiển thị.</summary>
public sealed record WidgetOption(string Value, string Label)
{
    // Cho phép viết gọn ["12", "24"] khi giá trị và chữ hiển thị giống nhau.
    public static implicit operator WidgetOption(string value) => new(value, value);

    // Trình đọc màn hình lấy tên mục trong ComboBox từ ToString
    public override string ToString() => Label;
}

/// <summary>
/// Một giá trị widget đăng ký với dashboard, khai báo trong IWidgetDefinition.Inputs.
/// Tạo bằng các hàm Text/Number/YesNo/List/Color; thêm .AsHidden() cho dữ liệu widget tự nhớ, không hiện trong cửa sổ cài đặt.
/// </summary>
public sealed partial record WidgetInput
{
    private WidgetInput(string name, string desc, WidgetInputType type)
    {
        Name = name;
        Desc = desc;
        Type = type;
    }

    public string Name { get; }
    public string Desc { get; }
    public WidgetInputType Type { get; }

    /// <summary>string (Text, List, Color), double (Number) hoặc bool (YesNo).</summary>
    public object Default { get; private init; } = "";
    public IReadOnlyList<WidgetOption> Options { get; private init; } = [];
    public double Min { get; private init; } = double.NegativeInfinity;
    public double Max { get; private init; } = double.PositiveInfinity;
    public double Step { get; private init; }
    public string Unit { get; private init; } = "";
    public string Hint { get; private init; } = "";
    public bool IsHidden { get; private init; }

    public static WidgetInput Text(string name, string desc, string defaultValue = "", string hint = "")
        => new(name, desc, WidgetInputType.Text) { Default = defaultValue, Hint = hint };

    /// <summary>Có đủ min và max thì cửa sổ cài đặt hiện thêm thanh trượt.</summary>
    public static WidgetInput Number(string name, string desc, double defaultValue = 0,
        double min = double.NegativeInfinity, double max = double.PositiveInfinity,
        double step = 1, string unit = "", string hint = "")
        => new WidgetInput(name, desc, WidgetInputType.Number)
        { Min = min, Max = max, Step = step, Unit = unit, Hint = hint }.WithDefault(defaultValue);

    public static WidgetInput YesNo(string name, string desc, bool defaultValue = false, string hint = "")
        => new(name, desc, WidgetInputType.YesNo) { Default = defaultValue, Hint = hint };

    /// <summary>Không ghi defaultValue thì lựa chọn đầu tiên là mặc định.</summary>
    public static WidgetInput List(string name, string desc, IReadOnlyList<WidgetOption> options,
        string? defaultValue = null, string hint = "")
    {
        if (options.Count == 0) throw new ArgumentException($"Input '{name}' cần ít nhất một lựa chọn.");
        return new WidgetInput(name, desc, WidgetInputType.List) { Options = options, Hint = hint }
            .WithDefault(defaultValue ?? options[0].Value);
    }

    /// <summary>Màu dạng #RRGGBB hoặc #AARRGGBB.</summary>
    public static WidgetInput Color(string name, string desc, string defaultValue, string hint = "")
        => new WidgetInput(name, desc, WidgetInputType.Color) { Hint = hint }.WithDefault(defaultValue);

    public WidgetInput AsHidden() => this with { IsHidden = true };

    private WidgetInput WithDefault(object value) => this with
    {
        Default = Normalize(value)
                  ?? throw new ArgumentException($"Giá trị mặc định '{value}' không hợp lệ cho input '{Name}'.")
    };

    /// <summary>Đưa giá trị về đúng kiểu và đúng giới hạn; null nếu không dùng được.</summary>
    public object? Normalize(object? value)
    {
        if (value is null) return null;
        switch (Type)
        {
            case WidgetInputType.YesNo:
                return value is bool ? value : bool.TryParse(value as string, out var b) ? b : null;

            case WidgetInputType.Number:
                if (value is bool) return null;
                if (!double.TryParse(Convert.ToString(value, CultureInfo.InvariantCulture),
                        NumberStyles.Float, CultureInfo.InvariantCulture, out var n) || !double.IsFinite(n))
                    return null;
                if (Step > 0)
                {
                    double origin = double.IsFinite(Min) ? Min : 0;
                    n = Math.Round(origin + Math.Round((n - origin) / Step) * Step, 10);
                }
                return Math.Clamp(n, Min, Max);

            case WidgetInputType.List:
                var key = Convert.ToString(value, CultureInfo.InvariantCulture);
                return Options.FirstOrDefault(o => o.Value == key)?.Value;

            case WidgetInputType.Color:
                var hex = (value as string)?.Trim().TrimStart('#') ?? "";
                return HexColor().IsMatch(hex) ? "#" + hex.ToUpperInvariant() : null;

            default:
                return Convert.ToString(value, CultureInfo.InvariantCulture);
        }
    }

    internal object? FromJson(JsonNode? node)
    {
        if (node is not JsonValue v) return null;
        if (v.TryGetValue<bool>(out var b)) return Normalize(b);
        if (v.TryGetValue<double>(out var d)) return Normalize(d);
        return v.TryGetValue<string>(out var s) ? Normalize(s) : null;
    }

    [GeneratedRegex("^([0-9A-Fa-f]{6}|[0-9A-Fa-f]{8})$")]
    private static partial Regex HexColor();
}
