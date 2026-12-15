# Kilo Phase H: widget Weather dùng style chung, 34 tỉnh/thành, FillPane

Điều kiện trước: bước G-1 (file `KILO_PHASE_G.md`) đã xong, tức `Themes/PaneStyles.xaml` đã có `WidgetBtn`, `WidgetIconBtn`, `WidgetComboBox`, `ThinScrollBar`.

Cách dùng: đưa Kilo từng bước một, chờ Kilo trả lời đúng một dòng "đã xong" rồi mới đưa bước tiếp theo. Mỗi bước nằm giữa hai đường kẻ ngang. Đặt file `WIDGET_GUIDE.md` mới vào repo (thay bản cũ) bằng tay, không cần qua Kilo.

---

## Bước H-1: Thêm style khung và chữ dùng chung, kiểm tra WarnBrush

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · không tự viết lại khối XAML ở cuối prompt, dán nguyên văn · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

File được phép đụng: `Themes/PaneStyles.xaml`. Chỉ được sửa thêm `Themes/DarkTheme.xaml` nếu việc 3 yêu cầu.

Việc cần làm:

1. Mở `Themes/PaneStyles.xaml`. Nếu chưa có key `WidgetBtn` thì DỪNG và báo "chưa làm bước G-1". Tìm trong toàn solution xem đã có key `WidgetCard`, `WidgetSectionTitle`, `WidgetCaption` chưa; nếu có thì DỪNG và báo.
2. Dán nguyên văn khối XAML ở cuối prompt vào ngay trước thẻ đóng `</ResourceDictionary>` của `Themes/PaneStyles.xaml`. Giữ nguyên mọi style hiện có.
3. Tìm trong toàn solution xem brush `WarnBrush` đã được định nghĩa ở đâu chưa (`x:Key="WarnBrush"` trong file XAML, hoặc chuỗi `"WarnBrush"` trong `Services/ThemeService.cs`). Nếu CHƯA có ở đâu cả, thêm vào `Themes/DarkTheme.xaml`, ngay sau dòng của `BorderBrush`: `<SolidColorBrush x:Key="WarnBrush" Color="#D97706"/>`. Nếu đã có thì không làm gì. Cuối cùng báo đã có sẵn hay vừa thêm.
4. Chạy `dotnet build`, phải 0 error.

Xong thì trả lời đúng một dòng: "Bước H-1 đã xong giờ đợi prompt bước H-2".

Khối XAML cần dán:

```xml
  <!-- ========== Widget layout và chữ dùng chung (Phase H) ========== -->

  <!-- Khung thẻ chuẩn của widget chạy ở chế độ FillPane -->
  <Style x:Key="WidgetCard" TargetType="Border">
    <Setter Property="Margin" Value="8"/>
    <Setter Property="Padding" Value="14"/>
    <Setter Property="CornerRadius" Value="10"/>
    <Setter Property="Background" Value="{DynamicResource SurfaceBrush}"/>
  </Style>

  <!-- Tiêu đề mục trong widget (vd "Trong ngày", "Cả tuần") -->
  <Style x:Key="WidgetSectionTitle" TargetType="TextBlock">
    <Setter Property="FontSize" Value="12"/>
    <Setter Property="FontWeight" Value="SemiBold"/>
    <Setter Property="Foreground" Value="{DynamicResource TextBrush}"/>
    <Setter Property="Margin" Value="0,0,0,6"/>
  </Style>

  <!-- Chữ phụ, chú thích -->
  <Style x:Key="WidgetCaption" TargetType="TextBlock">
    <Setter Property="FontSize" Value="11"/>
    <Setter Property="Foreground" Value="{DynamicResource MutedBrush}"/>
  </Style>
```

---

## Bước H-2: Danh sách đủ 34 tỉnh/thành cho widget Weather

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · không tự viết lại nội dung file mới, dán nguyên văn · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

File được phép đụng: `Widgets/Weather/WeatherCities.cs` (tạo mới), `Widgets/Weather/WeatherViewModel.cs`.

Lý do: danh sách cũ chỉ có 10 thành phố và constructor dùng `Cities.First(...)`, sẽ ném exception khi tên đã lưu không còn trong danh sách. Danh sách mới thay thế bằng 34 đơn vị hành chính cấp tỉnh, kèm hàm `Resolve` không bao giờ ném exception.

Việc cần làm:

1. Tạo file `Widgets/Weather/WeatherCities.cs` với đúng nội dung ở mục "File WeatherCities.cs" cuối prompt.
2. Mở `Widgets/Weather/WeatherViewModel.cs` và sửa 3 chỗ:
   a. Xóa toàn bộ field `private static readonly IReadOnlyList<CityLocation> Cities = new[] { ... };` (từ dòng khai báo đến dấu `};` đóng của nó).
   b. Đổi `public IReadOnlyList<CityLocation> CitiesList => Cities;` thành `public IReadOnlyList<CityLocation> CitiesList => WeatherCities.All;`
   c. Thay toàn bộ thân constructor `public WeatherViewModel(WidgetInstance instance) : base(instance)` bằng:

```csharp
    public WeatherViewModel(WidgetInstance instance) : base(instance)
    {
        _settings = GetSettings<WeatherSettings>();
        _dispatcher = System.Windows.Application.Current?.Dispatcher ?? Dispatcher.CurrentDispatcher;
        _lastFetchedUtc = _settings.LastFetchedUtc;

        var city = WeatherCities.Resolve(_settings.LocationName, _settings.Latitude, _settings.Longitude);
        _settings.Latitude = city.Latitude;
        _settings.Longitude = city.Longitude;
        _settings.LocationName = city.Name;

        // Gán thẳng field (không qua property) để KHÔNG kích hoạt OnSelectedCityChanged:
        // constructor không được lưu settings hay gọi mạng.
#pragma warning disable MVVMTK0034
        _locationName = city.Name;
        _selectedCity = city;
#pragma warning restore MVVMTK0034
    }
```

3. Không sửa gì khác trong file này ở bước này.
4. Chạy `dotnet build`, phải 0 error.

Xong thì trả lời đúng một dòng: "Bước H-2 đã xong giờ đợi prompt bước H-3".

File WeatherCities.cs:

```csharp
using System.Globalization;

namespace MiniDashboard.Widgets.Weather;

/// <summary>
/// 34 đơn vị hành chính cấp tỉnh (Nghị quyết 202/2025/QH15): 6 thành phố trực thuộc trung ương và 28 tỉnh.
/// Toạ độ là trung tâm chính trị - hành chính (tỉnh lỵ) theo Nghị quyết 60-NQ/TW. Giá trị gần đúng, đủ cho dự báo thời tiết.
/// </summary>
public static class WeatherCities
{
    private static readonly CityLocation[] Raw =
    {
        // 6 thành phố trực thuộc trung ương
        new CityLocation("Hà Nội", 21.0285, 105.8542),
        new CityLocation("Huế", 16.4637, 107.5909),
        new CityLocation("Hải Phòng", 20.8449, 106.6881),
        new CityLocation("Đà Nẵng", 16.0544, 108.2022),
        new CityLocation("Cần Thơ", 10.0452, 105.7469),
        new CityLocation("TP. Hồ Chí Minh", 10.8231, 106.6297),

        // 11 tỉnh giữ nguyên
        new CityLocation("Cao Bằng", 22.6657, 106.2522),
        new CityLocation("Lạng Sơn", 21.8537, 106.7615),
        new CityLocation("Quảng Ninh", 20.9712, 107.0448),     // Hạ Long
        new CityLocation("Lai Châu", 22.3864, 103.4703),
        new CityLocation("Điện Biên", 21.3860, 103.0230),      // Điện Biên Phủ
        new CityLocation("Sơn La", 21.3256, 103.9188),
        new CityLocation("Thanh Hóa", 19.8067, 105.7852),
        new CityLocation("Nghệ An", 18.6796, 105.6813),        // Vinh
        new CityLocation("Hà Tĩnh", 18.3428, 105.9057),

        // Tỉnh hình thành sau sáp nhập (toạ độ theo tỉnh lỵ mới)
        new CityLocation("Tuyên Quang", 21.8233, 105.2143),
        new CityLocation("Lào Cai", 21.7168, 104.8986),        // tỉnh lỵ đặt tại Yên Bái
        new CityLocation("Thái Nguyên", 21.5928, 105.8442),
        new CityLocation("Phú Thọ", 21.3227, 105.4020),        // Việt Trì
        new CityLocation("Bắc Ninh", 21.2819, 106.1975),       // tỉnh lỵ đặt tại Bắc Giang
        new CityLocation("Hưng Yên", 20.6464, 106.0511),
        new CityLocation("Ninh Bình", 20.2506, 105.9745),
        new CityLocation("Quảng Trị", 17.4689, 106.6223),      // tỉnh lỵ đặt tại Đồng Hới (Quảng Bình)
        new CityLocation("Quảng Ngãi", 15.1205, 108.8040),
        new CityLocation("Gia Lai", 13.7765, 109.2237),        // tỉnh lỵ đặt tại Quy Nhơn (Bình Định)
        new CityLocation("Khánh Hòa", 12.2388, 109.1967),      // Nha Trang
        new CityLocation("Lâm Đồng", 11.9404, 108.4583),       // Đà Lạt
        new CityLocation("Đắk Lắk", 12.6686, 108.0453),        // Buôn Ma Thuột
        new CityLocation("Đồng Nai", 10.9574, 106.8427),       // Biên Hòa
        new CityLocation("Tây Ninh", 10.5359, 106.4134),       // tỉnh lỵ đặt tại Tân An (Long An)
        new CityLocation("Vĩnh Long", 10.2538, 105.9722),
        new CityLocation("Đồng Tháp", 10.3600, 106.3600),      // tỉnh lỵ đặt tại Mỹ Tho (Tiền Giang)
        new CityLocation("Cà Mau", 9.1769, 105.1524),
        new CityLocation("An Giang", 10.0125, 105.0809),       // tỉnh lỵ đặt tại Rạch Giá (Kiên Giang)
    };

    /// <summary>Danh sách đã sắp theo bảng chữ cái tiếng Việt (bỏ tiền tố "TP. " khi sắp xếp).</summary>
    public static IReadOnlyList<CityLocation> All { get; } = Build();

    // Tên cũ (danh sách 10 thành phố trước đây) có thể đã được lưu trong settings của widget.
    private static readonly Dictionary<string, string> LegacyNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["TP.HCM"] = "TP. Hồ Chí Minh",
        ["Vũng Tàu"] = "TP. Hồ Chí Minh",
        ["Hà Giang"] = "Tuyên Quang",
        ["Nha Trang"] = "Khánh Hòa",
        ["Phú Quốc"] = "An Giang",
        ["Buôn Ma Thuột"] = "Đắk Lắk",
    };

    /// <summary>
    /// Tìm thành phố theo tên đã lưu; nếu không thấy thì thử tên cũ; cuối cùng chọn nơi gần nhất theo toạ độ.
    /// Không bao giờ ném exception.
    /// </summary>
    public static CityLocation Resolve(string? name, double latitude, double longitude)
    {
        if (!string.IsNullOrWhiteSpace(name))
        {
            var key = name.Trim();

            var exact = All.FirstOrDefault(c => string.Equals(c.Name, key, StringComparison.OrdinalIgnoreCase));
            if (exact is not null) return exact;

            if (LegacyNames.TryGetValue(key, out var mapped))
            {
                var renamed = All.FirstOrDefault(c => c.Name == mapped);
                if (renamed is not null) return renamed;
            }
        }

        return All.OrderBy(c => DistanceSquared(c, latitude, longitude)).First();
    }

    private static IReadOnlyList<CityLocation> Build()
    {
        var vi = StringComparer.Create(CultureInfo.GetCultureInfo("vi-VN"), ignoreCase: true);
        return Raw.OrderBy(c => SortKey(c.Name), vi).ToList();
    }

    private static string SortKey(string name)
        => name.StartsWith("TP. ", StringComparison.Ordinal) ? name[4..] : name;

    private static double DistanceSquared(CityLocation c, double latitude, double longitude)
    {
        double dLat = c.Latitude - latitude;
        double dLon = (c.Longitude - longitude) * Math.Cos(latitude * Math.PI / 180.0);
        return dLat * dLat + dLon * dLon;
    }
}
```

---

## Bước H-3: Sửa hành vi ViewModel của Weather (FillPane, đổi thành phố, chống gọi mạng liên tục)

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

File được phép đụng: `Widgets/Weather/WeatherViewModel.cs`.

Lý do (đã xác nhận khi đọc code):
- Khi lỗi mạng, `IsStale` vẫn trả về true nên `OnTick` (mỗi giây) gọi lại API liên tục. Cần thời gian chờ sau lỗi.
- Đổi thành phố khi đang tải bị bỏ qua vì `if (IsLoading) return;`, hiển thị dữ liệu của thành phố cũ. Cần cho phép tải lại ép buộc.
- Widget cần chạy FillPane giống Gmail: ViewModel phải implement `IFillPaneWidget`.

Việc cần làm:

1. Thêm `using MiniDashboard.Controls;` vào đầu file (cạnh các `using MiniDashboard...` khác) và thêm `IFillPaneWidget` vào khai báo class:
   `public sealed partial class WeatherViewModel : WidgetViewModelBase, IFillPaneWidget`
2. Thêm hai thành viên cạnh các field/hằng đã có:

```csharp
    private static readonly TimeSpan RetryDelay = TimeSpan.FromMinutes(1);
    private DateTime? _retryAfterUtc;
```

3. Thay toàn bộ method `IsStale` bằng:

```csharp
    private bool IsStale(DateTime nowUtc)
    {
        if (_retryAfterUtc is { } retryAt && nowUtc < retryAt) return false;
        if (HourlyItems.Count == 0 && DailyItems.Count == 0) return true;
        if (_lastFetchedUtc is null) return true;
        return nowUtc - _lastFetchedUtc.Value >= RefreshInterval;
    }
```

4. Thay toàn bộ method `OnSelectedCityChanged` bằng:

```csharp
    partial void OnSelectedCityChanged(CityLocation value)
    {
        if (value is null) return;
        _settings.Latitude = value.Latitude;
        _settings.Longitude = value.Longitude;
        _settings.LocationName = value.Name;
        LocationName = value.Name;
        SaveSettings(_settings);

        _lastFetchedUtc = null;   // dữ liệu đang hiển thị thuộc thành phố khác
        _retryAfterUtc = null;
        _ = FetchWeatherAsync(force: true);
    }
```

5. Thay toàn bộ method `FetchWeatherAsync` bằng:

```csharp
    private async Task FetchWeatherAsync(bool force = false)
    {
        if (IsLoading && !force) return;

        _cts?.Cancel();
        _cts = new CancellationTokenSource();
        var myCts = _cts;
        var ct = myCts.Token;

        try
        {
            IsLoading = true;
            ErrorMessage = "";

            string url = string.Format(CultureInfo.InvariantCulture,
                "https://api.open-meteo.com/v1/forecast?latitude={0:F4}&longitude={1:F4}" +
                "&current=temperature_2m,relative_humidity_2m,apparent_temperature,weather_code,wind_speed_10m" +
                "&hourly=temperature_2m,weather_code" +
                "&daily=weather_code,temperature_2m_max,temperature_2m_min" +
                "&timezone=auto&forecast_days=7",
                _settings.Latitude, _settings.Longitude);

            string json = await Http.GetStringAsync(url, ct).ConfigureAwait(false);
            if (ct.IsCancellationRequested) return;

            var dto = JsonSerializer.Deserialize<WeatherApiResponse>(json, JsonOptions);
            if (dto?.Current is null)
                throw new InvalidDataException("Dữ liệu thời tiết không hợp lệ.");

            await _dispatcher.InvokeAsync(() =>
            {
                if (!ct.IsCancellationRequested)
                    Apply(dto);
            });
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            try
            {
                await _dispatcher.InvokeAsync(() =>
                {
                    if (ct.IsCancellationRequested) return;
                    ErrorMessage = $"Không tải được thời tiết: {ex.Message}";
                    _retryAfterUtc = DateTime.UtcNow + RetryDelay;   // không thử lại mỗi giây
                });
            }
            catch
            {
            }
        }
        finally
        {
            try
            {
                await _dispatcher.InvokeAsync(() =>
                {
                    if (ReferenceEquals(_cts, myCts))
                        IsLoading = false;
                });
            }
            catch
            {
            }
        }
    }
```

6. Trong method `Apply`, thêm dòng `_retryAfterUtc = null;` ngay trước dòng `SaveSettings(_settings);`.
7. Method `Refresh` (RelayCommand) giữ nguyên, vẫn gọi `FetchWeatherAsync()` không tham số.
8. Chạy `dotnet build`, phải 0 error.

Xong thì trả lời đúng một dòng: "Bước H-3 đã xong giờ đợi prompt bước H-4".

---

## Bước H-4: Viết lại giao diện Weather (FillPane, style chung, icon và nhiệt độ theo AccentBrush)

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · không tự viết lại hay "cải tiến" nội dung file, thay nguyên văn · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

File được phép đụng: `Widgets/Weather/WeatherView.xaml`, `Widgets/Weather/WeatherView.xaml.cs`.

Việc cần làm:

1. Thay TOÀN BỘ nội dung `Widgets/Weather/WeatherView.xaml` bằng nội dung ở mục "File WeatherView.xaml" cuối prompt.
2. Thay TOÀN BỘ nội dung `Widgets/Weather/WeatherView.xaml.cs` bằng nội dung ở mục "File WeatherView.xaml.cs" cuối prompt.
3. Không đụng `WeatherDefinition.cs` (giữ `DesignWidth` và `DesignHeight` làm giá trị dự phòng).
4. Chạy `dotnet build`, phải 0 error.

Xong thì trả lời đúng một dòng: "Bước H-4 đã xong, chờ kết quả kiểm tra giao diện Weather".

File WeatherView.xaml:

```xml
<UserControl x:Class="MiniDashboard.Widgets.Weather.WeatherView"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:ctl="clr-namespace:MiniDashboard.Controls"
             xmlns:local="clr-namespace:MiniDashboard.Widgets.Weather"
             ctl:PaneHints.FillPane="True"
             MinWidth="220" MinHeight="180"
             Foreground="{DynamicResource TextBrush}">

  <UserControl.Resources>
    <BooleanToVisibilityConverter x:Key="BoolToVis"/>
  </UserControl.Resources>

  <Border Style="{DynamicResource WidgetCard}">
    <Grid>
      <Grid.RowDefinitions>
        <RowDefinition Height="Auto"/>
        <RowDefinition Height="*"/>
        <RowDefinition Height="Auto"/>
      </Grid.RowDefinitions>

      <!-- Hàng 1: chọn tỉnh/thành + làm mới -->
      <Grid Grid.Row="0" Margin="0,0,0,10">
        <Grid.ColumnDefinitions>
          <ColumnDefinition Width="Auto"/>
          <ColumnDefinition Width="*"/>
          <ColumnDefinition Width="Auto"/>
        </Grid.ColumnDefinitions>

        <TextBlock Grid.Column="0" Text="🌤️" FontSize="16" Margin="0,0,8,0"
                   Foreground="{DynamicResource AccentBrush}" VerticalAlignment="Center"/>

        <ComboBox Grid.Column="1"
                  Style="{DynamicResource WidgetComboBox}"
                  ItemsSource="{Binding CitiesList}"
                  SelectedItem="{Binding SelectedCity, Mode=TwoWay}"
                  DisplayMemberPath="Name"
                  ToolTip="Chọn tỉnh/thành"
                  VerticalAlignment="Center"/>

        <Button Grid.Column="2"
                Style="{DynamicResource WidgetIconBtn}"
                Content="↻" ToolTip="Làm mới"
                Command="{Binding RefreshCommand}"
                Margin="8,0,0,0"/>
      </Grid>

      <!-- Nội dung cuộn dọc khi ô thấp -->
      <ScrollViewer Grid.Row="1" Focusable="False"
                    VerticalScrollBarVisibility="Auto" HorizontalScrollBarVisibility="Disabled">
        <StackPanel>

          <!-- Hiện tại -->
          <Grid Margin="0,0,0,6">
            <Grid.ColumnDefinitions>
              <ColumnDefinition Width="Auto"/>
              <ColumnDefinition Width="Auto"/>
              <ColumnDefinition Width="*"/>
            </Grid.ColumnDefinitions>

            <TextBlock Grid.Column="0" Text="{Binding WeatherIcon}" FontSize="44" Margin="0,0,10,0"
                       Foreground="{DynamicResource AccentBrush}" VerticalAlignment="Center"/>

            <TextBlock Grid.Column="1" Text="{Binding CurrentTemp, StringFormat='{}{0:0}°C'}"
                       FontSize="48" FontWeight="Light"
                       Foreground="{DynamicResource AccentBrush}" VerticalAlignment="Center"/>

            <TextBlock Grid.Column="2" Text="{Binding WeatherDescription}"
                       Style="{DynamicResource WidgetCaption}" FontSize="12"
                       TextWrapping="Wrap" Margin="10,0,0,0" VerticalAlignment="Center"/>
          </Grid>

          <WrapPanel Margin="0,0,0,2">
            <TextBlock Text="{Binding FeelsLike, StringFormat='{}Cảm giác {0:0}°C'}"
                       Style="{DynamicResource WidgetCaption}" FontSize="12" Margin="0,0,12,0"/>
            <TextBlock Text="{Binding Humidity, StringFormat='{}Độ ẩm {0:0}%'}"
                       Style="{DynamicResource WidgetCaption}" FontSize="12" Margin="0,0,12,0"/>
            <TextBlock Text="{Binding WindSpeed, StringFormat='{}Gió {0:0} km/h'}"
                       Style="{DynamicResource WidgetCaption}" FontSize="12"/>
          </WrapPanel>

          <TextBlock Text="{Binding LastUpdated, StringFormat='{}Cập nhật: {0:dd/MM HH:mm}'}"
                     Style="{DynamicResource WidgetCaption}" Margin="0,2,0,14"/>

          <!-- Trong ngày: cuộn ngang, con lăn chuột cũng cuộn ngang -->
          <TextBlock Text="Trong ngày" Style="{DynamicResource WidgetSectionTitle}"/>
          <Border BorderBrush="{DynamicResource BorderBrush}" BorderThickness="1"
                  CornerRadius="8" Padding="6,6,6,2" Margin="0,0,0,14">
            <ScrollViewer Focusable="False"
                          HorizontalScrollBarVisibility="Auto" VerticalScrollBarVisibility="Disabled"
                          PreviewMouseWheel="HourlyScroll_PreviewMouseWheel">
              <ItemsControl ItemsSource="{Binding HourlyItems}">
                <ItemsControl.ItemsPanel>
                  <ItemsPanelTemplate>
                    <StackPanel Orientation="Horizontal"/>
                  </ItemsPanelTemplate>
                </ItemsControl.ItemsPanel>
                <ItemsControl.ItemTemplate>
                  <DataTemplate DataType="{x:Type local:HourlyForecastItem}">
                    <StackPanel Width="52" Margin="0,0,0,6" ToolTip="{Binding WeatherDescription}">
                      <TextBlock Text="{Binding HourText}" Style="{DynamicResource WidgetCaption}"
                                 HorizontalAlignment="Center"/>
                      <TextBlock Text="{Binding WeatherIcon}" FontSize="18" Margin="0,4,0,0"
                                 Foreground="{DynamicResource AccentBrush}" HorizontalAlignment="Center"/>
                      <TextBlock Text="{Binding Temperature, StringFormat='{}{0:0}°'}" FontSize="13" Margin="0,4,0,0"
                                 Foreground="{DynamicResource AccentBrush}" HorizontalAlignment="Center"/>
                    </StackPanel>
                  </DataTemplate>
                </ItemsControl.ItemTemplate>
              </ItemsControl>
            </ScrollViewer>
          </Border>

          <!-- Cả tuần -->
          <TextBlock Text="Cả tuần" Style="{DynamicResource WidgetSectionTitle}"/>
          <ItemsControl ItemsSource="{Binding DailyItems}">
            <ItemsControl.ItemTemplate>
              <DataTemplate DataType="{x:Type local:DailyForecastItem}">
                <Grid Margin="0,3" ToolTip="{Binding WeatherDescription}">
                  <Grid.ColumnDefinitions>
                    <ColumnDefinition Width="*"/>
                    <ColumnDefinition Width="Auto"/>
                    <ColumnDefinition Width="28"/>
                    <ColumnDefinition Width="32"/>
                    <ColumnDefinition Width="32"/>
                  </Grid.ColumnDefinitions>

                  <TextBlock Grid.Column="0" Text="{Binding DayText}" FontSize="12"
                             TextTrimming="CharacterEllipsis" VerticalAlignment="Center"/>
                  <TextBlock Grid.Column="1" Text="{Binding DateText}" Style="{DynamicResource WidgetCaption}"
                             Margin="6,0,0,0" VerticalAlignment="Center"/>
                  <TextBlock Grid.Column="2" Text="{Binding WeatherIcon}" FontSize="15"
                             Foreground="{DynamicResource AccentBrush}"
                             HorizontalAlignment="Center" VerticalAlignment="Center"/>
                  <TextBlock Grid.Column="3" Text="{Binding TemperatureMax, StringFormat='{}{0:0}°'}"
                             FontSize="13" FontWeight="SemiBold"
                             Foreground="{DynamicResource AccentBrush}"
                             HorizontalAlignment="Right" VerticalAlignment="Center"/>
                  <TextBlock Grid.Column="4" Text="{Binding TemperatureMin, StringFormat='{}{0:0}°'}"
                             FontSize="13" Foreground="{DynamicResource MutedBrush}"
                             HorizontalAlignment="Right" VerticalAlignment="Center"/>
                </Grid>
              </DataTemplate>
            </ItemsControl.ItemTemplate>
          </ItemsControl>

        </StackPanel>
      </ScrollViewer>

      <!-- Trạng thái: đang tải / lỗi -->
      <StackPanel Grid.Row="2" Margin="0,8,0,0">
        <StackPanel Orientation="Horizontal"
                    Visibility="{Binding IsLoading, Converter={StaticResource BoolToVis}}">
          <TextBlock Text="↻" FontSize="12" Margin="0,0,6,0"
                     Foreground="{DynamicResource AccentBrush}"/>
          <TextBlock Text="Đang tải thời tiết..." Style="{DynamicResource WidgetCaption}"/>
        </StackPanel>
        <TextBlock Text="{Binding ErrorMessage}" TextWrapping="Wrap"
                   Style="{DynamicResource WidgetCaption}"
                   Foreground="{DynamicResource WarnBrush}"
                   Visibility="{Binding HasError, Converter={StaticResource BoolToVis}}"/>
      </StackPanel>

    </Grid>
  </Border>
</UserControl>
```

File WeatherView.xaml.cs:

```csharp
using System.Windows.Controls;
using System.Windows.Input;

namespace MiniDashboard.Widgets.Weather;

public partial class WeatherView : UserControl
{
    public WeatherView() { InitializeComponent(); }

    // Chỉ xử lý giao diện: con lăn chuột cuộn ngang dải "Trong ngày".
    // Khi dải không tràn thì để sự kiện đi tiếp cho ScrollViewer dọc bên ngoài.
    private void HourlyScroll_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (sender is ScrollViewer sv && sv.ScrollableWidth > 0)
        {
            sv.ScrollToHorizontalOffset(sv.HorizontalOffset - e.Delta);
            e.Handled = true;
        }
    }
}
```

---

## Bước H-5: Cập nhật tài liệu dự án

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · chỉ thêm hoặc sửa các dòng nêu dưới đây, không viết lại cả file · không cần `dotnet build`.

File được phép đụng: `CONTEXT.md`, `README.md`, `ARCHITECTURE.md`.

Việc cần làm:

1. `CONTEXT.md`, mục "Widgets", phần "Implemented":
   - Dòng Clock (nếu chưa có dòng Clock thì thêm là mục 1): ghi rõ "Clock: kiểu số hoặc kiểu kim (`Controls/AnalogClockControl`), nút 🕒 ở góc trên phải hiện khi rê chuột, lưu `ClockSettings.UseAnalog`; FillPane".
   - Thêm mục: "**Weather** (`Widgets/Weather/`): Open-Meteo, chọn 1 trong 34 tỉnh/thành (`WeatherCities`), làm mới mỗi 15 phút khi đang hiện, có chờ 1 phút sau lỗi; FillPane; icon và nhiệt độ dùng `AccentBrush`".
   - Trong mục "Conventions", thêm dòng: "Quy tắc tạo widget và danh sách style/control dùng chung: xem `WIDGET_GUIDE.md`".
2. `README.md`, mục "Features": đổi dòng "Widgets: ..." thành "Widgets: Clock (số hoặc kim), Gmail Inbox, Koi Pond, Weather (34 tỉnh/thành); kế hoạch: system monitor, todo, pomodoro, pet, garden, relax".
3. `ARCHITECTURE.md`, mục 7 "Danh mục widget": thêm một hàng bảng cho **Weather** (Trạng thái "Đã có", Nội dung "Thời tiết hiện tại, 24 giờ tới, 7 ngày; chọn tỉnh/thành", Ghi chú kỹ thuật "Open-Meteo không cần key; FillPane; chờ 1 phút sau lỗi"). Trong mục 10 "Lộ trình và trạng thái", thêm một hàng giai đoạn "1e" ghi "Widget Weather, Clock kiểu kim, bộ style dùng chung (`WidgetBtn`, `WidgetComboBox`, `ThinScrollBar`, `WidgetCard`)" với trạng thái `[x]`.

Xong thì trả lời đúng một dòng: "Bước H-5 đã xong".
