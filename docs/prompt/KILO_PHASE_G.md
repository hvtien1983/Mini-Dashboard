# Kilo Phase G: style dùng chung cho control của widget

Cách dùng: đưa Kilo từng bước một, chờ Kilo trả lời đúng một dòng "đã xong" rồi mới đưa bước tiếp theo. Mỗi bước nằm giữa hai đường kẻ ngang.

---

## Bước G-1: Thêm bộ style dùng chung vào Themes/PaneStyles.xaml

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · không tự viết lại hay "cải tiến" khối XAML ở cuối prompt, dán nguyên văn · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

File được phép đụng: `Themes/PaneStyles.xaml`. Chỉ được sửa thêm `App.xaml` nếu việc 3 yêu cầu.

Mục tiêu: các control mặc định của Windows (ComboBox nền sáng, nút xám nhạt, thanh cuộn to) đang lạc tông trên theme tối, rõ nhất ở widget Gmail. Thêm 7 style bên dưới, hoàn toàn bằng `{DynamicResource}`, không hard-code màu.

Việc cần làm:

1. Mở `Themes/PaneStyles.xaml`. Giữ nguyên mọi style hiện có (`PaneComboBoxItem`, `PaneComboBox`, `PaneSplitter`, ...). Tìm trong toàn solution xem đã có key nào trùng với `WidgetBtn`, `WidgetIconBtn`, `WidgetComboBox`, `WidgetComboBoxItem`, `ThinScrollBar`, `ThinScrollThumb`, `ThinScrollPageButton` chưa. Nếu có thì DỪNG và báo tên key cùng file chứa nó.
2. Dán nguyên văn khối XAML ở cuối prompt vào ngay trước thẻ đóng `</ResourceDictionary>` của file. Không đổi thứ tự các style (style phía sau tham chiếu style phía trước bằng `StaticResource`).
3. Mở `App.xaml`, kiểm tra `Themes/PaneStyles.xaml` đã nằm trong `Application.Resources` → `ResourceDictionary.MergedDictionaries` chưa. Nếu chưa, thêm `<ResourceDictionary Source="Themes/PaneStyles.xaml"/>` ngay sau dòng của `Themes/DarkTheme.xaml`. Không gỡ chỗ merge nào khác. Lý do: style `ScrollBar` ngầm định phải có hiệu lực toàn app.
4. Chạy `dotnet build`, phải 0 error.

Xong thì trả lời đúng một dòng: "Bước G-1 đã xong giờ đợi prompt bước G-2".

Khối XAML cần dán:

```xml
  <!-- ========== Widget control styles (Phase G) ========== -->

  <!-- Nút chữ nhỏ gọn -->
  <Style x:Key="WidgetBtn" TargetType="Button">
    <Setter Property="Height" Value="24"/>
    <Setter Property="Padding" Value="8,2"/>
    <Setter Property="FontSize" Value="11"/>
    <Setter Property="Cursor" Value="Hand"/>
    <Setter Property="Background" Value="{DynamicResource SurfaceBrush}"/>
    <Setter Property="BorderBrush" Value="{DynamicResource BorderBrush}"/>
    <Setter Property="BorderThickness" Value="1"/>
    <Setter Property="Foreground" Value="{DynamicResource TextBrush}"/>
    <Setter Property="HorizontalContentAlignment" Value="Center"/>
    <Setter Property="VerticalContentAlignment" Value="Center"/>
    <Setter Property="FocusVisualStyle" Value="{x:Null}"/>
    <Setter Property="SnapsToDevicePixels" Value="True"/>
    <Setter Property="Template">
      <Setter.Value>
        <ControlTemplate TargetType="Button">
          <Border x:Name="Bd" CornerRadius="6"
                  Background="{TemplateBinding Background}"
                  BorderBrush="{TemplateBinding BorderBrush}"
                  BorderThickness="{TemplateBinding BorderThickness}">
            <Grid>
              <Border x:Name="Overlay" CornerRadius="5" IsHitTestVisible="False"
                      Background="{DynamicResource TextBrush}" Opacity="0"/>
              <ContentPresenter Margin="{TemplateBinding Padding}"
                                HorizontalAlignment="{TemplateBinding HorizontalContentAlignment}"
                                VerticalAlignment="{TemplateBinding VerticalContentAlignment}"
                                RecognizesAccessKey="True"/>
            </Grid>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property="IsMouseOver" Value="True">
              <Setter TargetName="Bd" Property="BorderBrush" Value="{DynamicResource AccentBrush}"/>
              <Setter TargetName="Overlay" Property="Opacity" Value="0.08"/>
            </Trigger>
            <Trigger Property="IsPressed" Value="True">
              <Setter TargetName="Bd" Property="Opacity" Value="0.85"/>
              <Setter TargetName="Overlay" Property="Opacity" Value="0.14"/>
            </Trigger>
            <Trigger Property="IsEnabled" Value="False">
              <Setter Property="Opacity" Value="0.5"/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <!-- Nút vuông nhỏ cho icon (vd nút Làm mới) -->
  <Style x:Key="WidgetIconBtn" TargetType="Button" BasedOn="{StaticResource WidgetBtn}">
    <Setter Property="Width" Value="24"/>
    <Setter Property="Padding" Value="0"/>
    <Setter Property="FontSize" Value="14"/>
  </Style>

  <!-- Thanh cuộn mảnh: vùng bấm 8px, con trượt nhìn thấy 5px -->
  <Style x:Key="ThinScrollPageButton" TargetType="RepeatButton">
    <Setter Property="OverridesDefaultStyle" Value="True"/>
    <Setter Property="Focusable" Value="False"/>
    <Setter Property="IsTabStop" Value="False"/>
    <Setter Property="Template">
      <Setter.Value>
        <ControlTemplate TargetType="RepeatButton">
          <Border Background="Transparent"/>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <Style x:Key="ThinScrollThumb" TargetType="Thumb">
    <Setter Property="OverridesDefaultStyle" Value="True"/>
    <Setter Property="IsTabStop" Value="False"/>
    <Setter Property="Template">
      <Setter.Value>
        <ControlTemplate TargetType="Thumb">
          <Border x:Name="Bd" Margin="1.5" CornerRadius="2.5" Opacity="0.45"
                  Background="{DynamicResource MutedBrush}"/>
          <ControlTemplate.Triggers>
            <Trigger Property="IsMouseOver" Value="True">
              <Setter TargetName="Bd" Property="Opacity" Value="0.9"/>
            </Trigger>
            <Trigger Property="IsDragging" Value="True">
              <Setter TargetName="Bd" Property="Opacity" Value="0.9"/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <Style x:Key="ThinScrollBar" TargetType="ScrollBar">
    <Setter Property="OverridesDefaultStyle" Value="True"/>
    <Setter Property="Background" Value="Transparent"/>
    <Setter Property="Width" Value="8"/>
    <Setter Property="MinWidth" Value="8"/>
    <Setter Property="Template">
      <Setter.Value>
        <ControlTemplate TargetType="ScrollBar">
          <Grid Background="Transparent" SnapsToDevicePixels="True">
            <Track x:Name="PART_Track" IsDirectionReversed="True">
              <Track.DecreaseRepeatButton>
                <RepeatButton Command="ScrollBar.PageUpCommand"
                              Style="{StaticResource ThinScrollPageButton}"/>
              </Track.DecreaseRepeatButton>
              <Track.Thumb>
                <Thumb Style="{StaticResource ThinScrollThumb}"/>
              </Track.Thumb>
              <Track.IncreaseRepeatButton>
                <RepeatButton Command="ScrollBar.PageDownCommand"
                              Style="{StaticResource ThinScrollPageButton}"/>
              </Track.IncreaseRepeatButton>
            </Track>
          </Grid>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
    <Style.Triggers>
      <Trigger Property="Orientation" Value="Horizontal">
        <Setter Property="Width" Value="Auto"/>
        <Setter Property="MinWidth" Value="0"/>
        <Setter Property="Height" Value="8"/>
        <Setter Property="MinHeight" Value="8"/>
        <Setter Property="Template">
          <Setter.Value>
            <ControlTemplate TargetType="ScrollBar">
              <Grid Background="Transparent" SnapsToDevicePixels="True">
                <Track x:Name="PART_Track" IsDirectionReversed="False">
                  <Track.DecreaseRepeatButton>
                    <RepeatButton Command="ScrollBar.PageLeftCommand"
                                  Style="{StaticResource ThinScrollPageButton}"/>
                  </Track.DecreaseRepeatButton>
                  <Track.Thumb>
                    <Thumb Style="{StaticResource ThinScrollThumb}"/>
                  </Track.Thumb>
                  <Track.IncreaseRepeatButton>
                    <RepeatButton Command="ScrollBar.PageRightCommand"
                                  Style="{StaticResource ThinScrollPageButton}"/>
                  </Track.IncreaseRepeatButton>
                </Track>
              </Grid>
            </ControlTemplate>
          </Setter.Value>
        </Setter>
      </Trigger>
    </Style.Triggers>
  </Style>

  <!-- Áp cho mọi ScrollBar trong app -->
  <Style TargetType="ScrollBar" BasedOn="{StaticResource ThinScrollBar}"/>

  <!-- ComboBox gọn: dùng cho các ô chọn trong widget (vd Mục/Nhãn của Gmail) -->
  <Style x:Key="WidgetComboBoxItem" TargetType="ComboBoxItem">
    <Setter Property="OverridesDefaultStyle" Value="True"/>
    <Setter Property="Foreground" Value="{DynamicResource TextBrush}"/>
    <Setter Property="FontSize" Value="12"/>
    <Setter Property="Padding" Value="8,4"/>
    <Setter Property="Cursor" Value="Hand"/>
    <Setter Property="SnapsToDevicePixels" Value="True"/>
    <Setter Property="HorizontalContentAlignment" Value="Stretch"/>
    <Setter Property="Template">
      <Setter.Value>
        <ControlTemplate TargetType="ComboBoxItem">
          <Border x:Name="Bd" CornerRadius="4" Background="Transparent"
                  Padding="{TemplateBinding Padding}">
            <ContentPresenter HorizontalAlignment="{TemplateBinding HorizontalContentAlignment}"/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property="IsHighlighted" Value="True">
              <Setter TargetName="Bd" Property="Background" Value="{DynamicResource BorderBrush}"/>
            </Trigger>
            <Trigger Property="IsSelected" Value="True">
              <Setter Property="Foreground" Value="{DynamicResource AccentBrush}"/>
              <Setter Property="FontWeight" Value="SemiBold"/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <Style x:Key="WidgetComboBox" TargetType="ComboBox">
    <Setter Property="OverridesDefaultStyle" Value="True"/>
    <Setter Property="Height" Value="24"/>
    <Setter Property="FontSize" Value="11"/>
    <Setter Property="Padding" Value="8,0,26,0"/>
    <Setter Property="Cursor" Value="Hand"/>
    <Setter Property="Foreground" Value="{DynamicResource TextBrush}"/>
    <Setter Property="Background" Value="{DynamicResource SurfaceBrush}"/>
    <Setter Property="BorderBrush" Value="{DynamicResource BorderBrush}"/>
    <Setter Property="BorderThickness" Value="1"/>
    <Setter Property="FocusVisualStyle" Value="{x:Null}"/>
    <Setter Property="ScrollViewer.HorizontalScrollBarVisibility" Value="Disabled"/>
    <Setter Property="ScrollViewer.VerticalScrollBarVisibility" Value="Auto"/>
    <Setter Property="ItemContainerStyle" Value="{StaticResource WidgetComboBoxItem}"/>
    <Setter Property="Template">
      <Setter.Value>
        <ControlTemplate TargetType="ComboBox">
          <Grid x:Name="Root" SnapsToDevicePixels="True">
            <Border x:Name="Bd" CornerRadius="6"
                    Background="{TemplateBinding Background}"
                    BorderBrush="{TemplateBinding BorderBrush}"
                    BorderThickness="{TemplateBinding BorderThickness}"/>
            <ToggleButton ClickMode="Press" Focusable="False"
                          IsChecked="{Binding IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}">
              <ToggleButton.Template>
                <ControlTemplate TargetType="ToggleButton">
                  <Border Background="Transparent"/>
                </ControlTemplate>
              </ToggleButton.Template>
            </ToggleButton>
            <ContentPresenter Margin="{TemplateBinding Padding}"
                              VerticalAlignment="Center" HorizontalAlignment="Left"
                              IsHitTestVisible="False"
                              Content="{TemplateBinding SelectionBoxItem}"
                              ContentTemplate="{TemplateBinding SelectionBoxItemTemplate}"
                              ContentTemplateSelector="{TemplateBinding ItemTemplateSelector}"
                              ContentStringFormat="{TemplateBinding SelectionBoxItemStringFormat}"/>
            <Path Data="M 0 0 L 4 4 L 8 0" Stroke="{DynamicResource MutedBrush}" StrokeThickness="1.5"
                  StrokeStartLineCap="Round" StrokeEndLineCap="Round" StrokeLineJoin="Round"
                  HorizontalAlignment="Right" VerticalAlignment="Center"
                  Margin="0,0,9,0" IsHitTestVisible="False"/>
            <Popup x:Name="PART_Popup" Placement="Bottom" Focusable="False"
                   AllowsTransparency="True" PopupAnimation="Fade"
                   IsOpen="{Binding IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}">
              <Border MinWidth="{Binding ActualWidth, ElementName=Root}"
                      MaxHeight="{TemplateBinding MaxDropDownHeight}"
                      Margin="0,4,0,0" Padding="3" CornerRadius="6" BorderThickness="1"
                      Background="{DynamicResource SolidBgBrush}"
                      BorderBrush="{DynamicResource BorderBrush}">
                <ScrollViewer SnapsToDevicePixels="True">
                  <StackPanel IsItemsHost="True" KeyboardNavigation.DirectionalNavigation="Contained"/>
                </ScrollViewer>
              </Border>
            </Popup>
          </Grid>
          <ControlTemplate.Triggers>
            <Trigger Property="IsMouseOver" Value="True">
              <Setter TargetName="Bd" Property="BorderBrush" Value="{DynamicResource AccentBrush}"/>
            </Trigger>
            <Trigger Property="IsDropDownOpen" Value="True">
              <Setter TargetName="Bd" Property="BorderBrush" Value="{DynamicResource AccentBrush}"/>
            </Trigger>
            <Trigger Property="IsEnabled" Value="False">
              <Setter Property="Opacity" Value="0.5"/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>
```

---

## Bước G-2: Áp style mới cho widget GmailInbox

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

File được phép đụng: View XAML của widget Gmail, thường là `Widgets/GmailInbox/GmailInboxView.xaml` (nếu tên khác, mở thư mục `Widgets/GmailInbox/` để tìm file `*View.xaml`). Không đụng code-behind, ViewModel, `Themes/*`.

Quy tắc: chỉ thêm hoặc đổi thuộc tính `Style` (và xóa các thuộc tính đặt cứng gây cản trở style). Không đổi layout, binding, Command, `x:Name`. Luôn dùng `{DynamicResource ...}` khi gán style, không dùng `StaticResource`.

Việc cần làm:

1. Nút Làm mới (icon `↻`): `Style="{DynamicResource WidgetIconBtn}"`.
2. Nút Đăng nhập và Đăng xuất: `Style="{DynamicResource WidgetBtn}"`.
3. ComboBox Mục/Nhãn: `Style="{DynamicResource WidgetComboBox}"`. Xóa các thuộc tính `Background`, `Foreground`, `BorderBrush`, `Height`, `FontSize` đặt cứng trên ComboBox này (nếu có) và `ItemContainerStyle` đặt tay (nếu có). Giữ nguyên `ItemsSource`, `SelectedItem`, `DisplayMemberPath`, `ItemTemplate`.
4. Nút đóng `✕` của banner "Mail mới" (nếu có): `Style="{DynamicResource WidgetIconBtn}"` kèm `Width="20" Height="20"` đặt tại chỗ.
5. Nút hoặc ComboBox nào khác trong file: làm tương tự theo quy tắc trên. Thanh cuộn của danh sách thư không cần sửa, đã có style ngầm định từ bước G-1.
6. Chạy `dotnet build`, phải 0 error.

Xong thì trả lời đúng một dòng: "Bước G-2 đã xong, chờ kết quả kiểm tra giao diện Gmail".
