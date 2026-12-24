using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using MiniDashboard.Models;

namespace MiniDashboard.Widgets.LunarCalendar;

/// <summary>Biểu mẫu thêm hoặc sửa một ngày tự thêm.</summary>
public sealed partial class PersonalDayEditor : ObservableObject
{
    private const int MinYear = 1000;
    private const int MaxYear = 2100;

    private readonly PersonalDay? _source;
    private readonly DateOnly _today;
    private readonly DateOnly? _seed;

    /// <param name="source">Ngày cần sửa, null khi thêm mới.</param>
    /// <param name="seed">Ngày chọn sẵn khi thêm mới từ lịch tháng.</param>
    public PersonalDayEditor(PersonalDay? source, DateOnly? seed, DateOnly today)
    {
        _source = source;
        _today = today;
        _seed = source is null ? seed ?? today : null;

        var (day, month) = _seed is { } date ? DayMonth(date, lunar: true) : (source!.Day, source.Month);
#pragma warning disable MVVMTK0034
        _title = source?.Title ?? "";
        _kindIndex = (int)(source?.Kind ?? PersonalDayKind.Memorial);
        _calendarIndex = source is { IsLunar: false } ? 1 : 0;
        _dayIndex = day - 1;
        _monthIndex = month - 1;
        _yearText = source?.Year?.ToString(CultureInfo.InvariantCulture) ?? "";
        _note = source?.Note ?? "";
#pragma warning restore MVVMTK0034
    }

    public static IReadOnlyList<string> Calendars { get; } = ["Âm lịch", "Dương lịch"];
    public static IReadOnlyList<int> Days { get; } = [.. Enumerable.Range(1, 31)];
    public static IReadOnlyList<int> Months { get; } = [.. Enumerable.Range(1, 12)];

    public bool IsNew => _source is null;
    public bool CanDelete => !IsNew;
    public Guid? SourceId => _source?.Id;
    public string Heading => IsNew ? "Thêm ngày" : "Sửa ngày";

    [ObservableProperty]
    private string _title;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Preview))]
    private int _kindIndex;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Preview))]
    private int _calendarIndex;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Preview))]
    private int _dayIndex;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Preview))]
    private int _monthIndex;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Preview))]
    private string _yearText;

    [ObservableProperty]
    private string _note;

    /// <summary>Đã bấm Xóa một lần, đang chờ bấm lần nữa.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DeleteText))]
    private bool _isConfirmingDelete;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string _error = "";

    public bool HasError => Error.Length > 0;
    public string DeleteText => IsConfirmingDelete ? "Bấm lần nữa để xóa" : "Xóa";

    /// <summary>Cho thấy ngay lần tới rơi vào ngày nào, để phát hiện nhập nhầm âm và dương.</summary>
    public string Preview
    {
        get
        {
            if (Validate(out var day).Length > 0) return "";
            var next = PersonalDayRules.NextOccurrence(day, _today);
            var lunar = LunarMath.FromSolar(next);
            var count = PersonalDayRules.CountText(day, next);
            return $"Lần tới: {AlmanacDay.Weekday(next)}, {next:dd/MM/yyyy} (âm {lunar.Day}/{lunar.Month})"
                   + (count.Length > 0 ? $", {count}" : "");
        }
    }

    /// <summary>Trả về null và đặt Error khi dữ liệu nhập chưa hợp lệ.</summary>
    public PersonalDay? Build()
    {
        Error = string.IsNullOrWhiteSpace(Title) ? "Nhập tên ngày." : Validate(out _);
        if (HasError) return null;
        Validate(out var day);
        return day;
    }

    // Ngày lấy từ lịch và chưa bị sửa: đổi loại lịch thì đổi luôn số, vẫn là đúng ngày đó
    partial void OnCalendarIndexChanged(int oldValue, int newValue)
    {
        if (_seed is not { } seed || (DayIndex + 1, MonthIndex + 1) != DayMonth(seed, lunar: oldValue == 0)) return;
        var (day, month) = DayMonth(seed, lunar: newValue == 0);
        DayIndex = day - 1;
        MonthIndex = month - 1;
    }

    // Sửa ô nào cũng xoá thông báo lỗi của lần bấm Lưu trước
    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.PropertyName is nameof(Title) or nameof(KindIndex) or nameof(CalendarIndex)
            or nameof(DayIndex) or nameof(MonthIndex) or nameof(YearText))
            Error = "";
    }

    private string Validate(out PersonalDay day)
    {
        bool isLunar = CalendarIndex == 0;
        day = new PersonalDay
        {
            Title = Title.Trim(),
            Kind = (PersonalDayKind)KindIndex,
            IsLunar = isLunar,
            Day = DayIndex + 1,
            Month = MonthIndex + 1,
            Note = Note.Trim()
        };
        if (_source is not null) day.Id = _source.Id;

        // Năm 2000 là năm nhuận nên 29/2 được chấp nhận
        int maxDay = isLunar ? 30 : DateTime.DaysInMonth(2000, day.Month);
        if (day.Day > maxDay)
            return $"Tháng {day.Month} {(isLunar ? "âm" : "dương")} lịch không có ngày {day.Day}.";

        if (YearText.Trim().Length > 0)
        {
            if (!int.TryParse(YearText.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int year)
                || year is < MinYear or > MaxYear)
                return $"Năm phải từ {MinYear} đến {MaxYear}, hoặc để trống.";
            day.Year = year;
        }
        return "";
    }

    private static (int Day, int Month) DayMonth(DateOnly date, bool lunar)
    {
        if (!lunar) return (date.Day, date.Month);
        var l = LunarMath.FromSolar(date);
        return (l.Day, l.Month);
    }
}
