using System.Text.Json.Nodes;
using MiniDashboard.Core.Settings;
using MiniDashboard.Models;

namespace MiniDashboard.Core;

public interface IWidgetDefinition
{
    string Key { get; }
    string DisplayName { get; }
    string Icon { get; }
    WidgetSize DefaultSize { get; }
    bool AllowMultiple { get; }
    WidgetViewModelBase Create(IServiceProvider services, WidgetInstance instance);

    /// <summary>Các giá trị widget dùng: tên, mô tả, kiểu, mặc định. Dashboard dựng cửa sổ cài đặt từ danh sách này.</summary>
    IReadOnlyList<WidgetInput> Inputs => [];

    /// <summary>Đổi dữ liệu do phiên bản cũ lưu sang tên input mới (xoá khoá cũ sau khi đổi). Chạy trước Create.</summary>
    void MigrateSettings(JsonObject values) { }

    /// <summary>Kích thước "thiết kế" của widget. Khung Pane scale widget theo tỉ lệ này.</summary>
    double DesignWidth => 300;
    double DesignHeight => 200;

    /// <summary>Cỡ cửa sổ nhỏ nhất khi widget ở desktop. Đặt đủ lớn để các nút chính luôn hiện đủ.</summary>
    double MinDesktopWidth => 220;
    double MinDesktopHeight => 140;
}