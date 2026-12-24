using System.Text.Json;
using System.Text.Json.Nodes;

namespace MiniDashboard.Core.Settings;

/// <summary>
/// Giá trị các input của một thẻ widget. Tên input không phân biệt hoa thường.
/// Đọc input chưa đăng ký là lỗi lập trình nên ném exception; giá trị đã lưu bị hỏng thì trả về mặc định.
/// Chỉ dùng trên luồng giao diện.
/// </summary>
public sealed class WidgetSettings
{
    private readonly Dictionary<string, WidgetInput> _inputs;
    private readonly JsonObject _values;

    public WidgetSettings(IReadOnlyList<WidgetInput> inputs, string json)
    {
        Inputs = inputs;
        _inputs = inputs.ToDictionary(i => i.Name, StringComparer.OrdinalIgnoreCase);
        _values = Parse(json);
    }

    public IReadOnlyList<WidgetInput> Inputs { get; }

    public bool HasVisibleInputs => Inputs.Any(i => !i.IsHidden);

    /// <summary>Tham số là tên input vừa đổi, đúng như lúc đăng ký.</summary>
    public event Action<string>? Changed;

    public string GetText(string name) => Read<string>(name);
    public double GetNumber(string name) => Read<double>(name);
    public int GetInt(string name) => (int)Math.Round(Math.Clamp(Read<double>(name), int.MinValue, int.MaxValue));
    public bool GetBool(string name) => Read<bool>(name);

    /// <summary>Giá trị không hợp lệ bị bỏ qua; số ngoài khoảng được kéo về giới hạn. Trùng giá trị cũ thì không báo đổi.</summary>
    public void Set(string name, object value)
    {
        var input = Find(name);
        var normalized = input.Normalize(value);
        if (normalized is null || normalized.Equals(Value(input))) return;
        _values[input.Name] = normalized switch
        {
            bool b => JsonValue.Create(b),
            double d => JsonValue.Create(d),
            _ => JsonValue.Create((string)normalized)
        };
        Changed?.Invoke(input.Name);
    }

    /// <summary>Đưa các input đang hiện về mặc định. Input ẩn là dữ liệu của widget nên giữ nguyên.</summary>
    public void ResetVisible()
    {
        foreach (var input in Inputs.Where(i => !i.IsHidden))
        {
            var before = Value(input);
            if (_values.Remove(input.Name) && !before.Equals(input.Default))
                Changed?.Invoke(input.Name);
        }
    }

    public string ToJson() => _values.ToJsonString();

    /// <summary>Cho definition đổi dữ liệu của phiên bản cũ sang tên input mới trước khi tạo widget.</summary>
    public static string Migrate(string json, Action<JsonObject> migrate)
    {
        var values = Parse(json);
        try
        {
            migrate(values);
            return values.ToJsonString();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Không chuyển được cài đặt cũ của widget: {ex.Message}");
            return json;
        }
    }

    private T Read<T>(string name)
    {
        var input = Find(name);
        return Value(input) is T value
            ? value
            : throw new InvalidOperationException($"Input '{input.Name}' kiểu {input.Type}, không đọc được dạng {typeof(T).Name}.");
    }

    private object Value(WidgetInput input)
        => (_values.TryGetPropertyValue(input.Name, out var node) ? input.FromJson(node) : null) ?? input.Default;

    private WidgetInput Find(string name)
        => _inputs.TryGetValue(name, out var input)
            ? input
            : throw new ArgumentException($"Input '{name}' chưa được đăng ký trong Inputs của widget.");

    private static JsonObject Parse(string json)
    {
        var options = new JsonNodeOptions { PropertyNameCaseInsensitive = true };
        try
        {
            if (JsonNode.Parse(json, options) is JsonObject values)
            {
                _ = values.Count;   // JsonObject đọc trễ: buộc báo lỗi khoá trùng ngay tại đây
                return values;
            }
        }
        catch (Exception ex) when (ex is JsonException or ArgumentException) { }
        return new JsonObject(options);
    }
}
