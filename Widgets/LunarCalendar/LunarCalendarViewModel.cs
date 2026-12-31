using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MiniDashboard.Controls;
using MiniDashboard.Core;
using MiniDashboard.Models;

namespace MiniDashboard.Widgets.LunarCalendar;

public sealed partial class LunarCalendarViewModel : WidgetViewModelBase, IFillPaneWidget
{
    public const int PageCount = 3;
    private const int SheetPage = 0;
    private const int ListPage = 2;

    private static readonly string[] PageTitles = ["Tờ lịch", "Lịch tháng", "Ngày của bạn"];
    private static readonly string[] MondayFirst = ["T2", "T3", "T4", "T5", "T6", "T7", "CN"];
    private static readonly string[] SundayFirst = ["CN", "T2", "T3", "T4", "T5", "T6", "T7"];

    private readonly IPersonalDayStore _store;
    private IReadOnlyList<PersonalDay> _personalDays = [];
    private bool _isShown;
    private bool _isLoaded;
    private DateOnly _today;
    private DateOnly _month;   // ngày 1 của tháng đang xem

    public LunarCalendarViewModel(WidgetInstance instance, IPersonalDayStore store) : base(instance)
    {
        _store = store;
        _today = DateOnly.FromDateTime(DateTime.Now);
        _month = FirstOfMonth(_today);
#pragma warning disable MVVMTK0034
        _pageIndex = Settings.GetInt(LunarCalendarDefinition.Page);
        _sheet = new AlmanacDay(_today);
#pragma warning restore MVVMTK0034
    }

    public override void OnShown()
    {
        _isShown = true;
        CheckNewDay();
        if (!_isLoaded) Reload();
    }

    public override void OnHidden() => _isShown = false;

    public override void OnTick(DateTime nowUtc)
    {
        if (_isShown) CheckNewDay();
    }

    protected override void OnDispose() => _isShown = false;

    protected override void OnSettingChanged(string name)
    {
        switch (name)
        {
            case LunarCalendarDefinition.FirstDay:
                OnPropertyChanged(nameof(WeekHeaders));
                RefreshMonth();
                break;
            case LunarCalendarDefinition.ShowVerse:
                OnPropertyChanged(nameof(ShowVerse));
                break;
            case LunarCalendarDefinition.UpcomingCount:
                RefreshUpcoming();
                break;
            case LunarCalendarDefinition.RemindDays:
                OnPropertyChanged(nameof(Reminder));
                OnPropertyChanged(nameof(HasReminder));
                break;
        }
    }

    // Qua nửa đêm: tờ lịch và lịch tháng đang ở hôm nay thì sang ngày mới, đang xem ngày khác thì giữ nguyên
    private void CheckNewDay()
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        if (today == _today) return;
        bool followSheet = IsSheetToday;
        bool followMonth = IsCurrentMonth;
        _today = today;
        if (followSheet) Sheet = new AlmanacDay(today);
        if (followMonth) _month = FirstOfMonth(today);
        RefreshAll();
    }

    // ---------- Chuyển trang ----------

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PageTitle))]
    [NotifyCanExecuteChangedFor(nameof(PreviousPageCommand))]
    [NotifyCanExecuteChangedFor(nameof(NextPageCommand))]
    private int _pageIndex;

    partial void OnPageIndexChanged(int value) => Settings.Set(LunarCalendarDefinition.Page, value);

    public string PageTitle => PageTitles[PageIndex];

    private bool CanGoPrevious => PageIndex > 0;
    private bool CanGoNext => PageIndex < PageCount - 1;

    [RelayCommand(CanExecute = nameof(CanGoPrevious))]
    private void PreviousPage() => PageIndex--;

    [RelayCommand(CanExecute = nameof(CanGoNext))]
    private void NextPage() => PageIndex++;

    // ---------- Trang 1: tờ lịch ----------

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Verse))]
    [NotifyPropertyChangedFor(nameof(IsSheetToday))]
    [NotifyPropertyChangedFor(nameof(SheetPersonal))]
    [NotifyPropertyChangedFor(nameof(HasSheetPersonal))]
    [NotifyPropertyChangedFor(nameof(Reminder))]
    [NotifyPropertyChangedFor(nameof(HasReminder))]
    private AlmanacDay _sheet;

    public bool IsSheetToday => Sheet.Date == _today;
    public string Verse => FolkVerses.For(Sheet.Date);
    public bool ShowVerse => Settings.GetBool(LunarCalendarDefinition.ShowVerse);

    public string SheetPersonal => PersonalOn(Sheet.Date);
    public bool HasSheetPersonal => SheetPersonal.Length > 0;

    /// <summary>Các ngày tự thêm sắp tới, chỉ hiện trên tờ lịch của hôm nay.</summary>
    public string Reminder
    {
        get
        {
            if (!IsSheetToday) return "";
            int limit = Settings.GetInt(LunarCalendarDefinition.RemindDays);
            return string.Join("\n", Items
                .Select(i => (Item: i, Days: i.Next.DayNumber - _today.DayNumber))
                .Where(x => x.Days > 0 && x.Days <= limit)
                .Take(3)
                .Select(x => $"{x.Item.Icon} {x.Item.Title}: {x.Item.LeftText}"));
        }
    }

    public bool HasReminder => Reminder.Length > 0;

    [ObservableProperty]
    private IReadOnlyList<UpcomingDay> _upcoming = [];

    private void RefreshUpcoming()
    {
        int limit = Settings.GetInt(LunarCalendarDefinition.UpcomingCount);
        var tomorrow = _today.AddDays(1);
        var personal = Items
            .Select(item => (item.Source, Date: item.Next == _today
                ? PersonalDayRules.NextOccurrence(item.Source, tomorrow)
                : item.Next))
            .Where(item => item.Date >= tomorrow && item.Date <= LunarMath.MaxDate)
            .ToLookup(item => item.Date, item => MakeRow(item.Date,
                PersonalDayTexts.WithCount(item.Source, item.Date), isPersonal: true));

        var rows = new List<UpcomingDay>(limit + 1);
        for (var date = tomorrow; date <= LunarMath.MaxDate && rows.Count < limit; date = date.AddDays(1))
        {
            rows.AddRange(personal[date].Take(limit - rows.Count));
            if (rows.Count == limit) break;

            rows.AddRange(new AlmanacDay(date).Holidays
                .Where(holiday => !holiday.HideFromUpcoming)
                .Take(limit - rows.Count)
                .Select(holiday => MakeRow(date, holiday.Name, isPersonal: false)));
        }

        if (personal.Count > 0 && !rows.Any(row => row.IsPersonal))
            rows.Add(personal.MinBy(group => group.Key)!.First());

        Upcoming = rows;

        UpcomingDay MakeRow(DateOnly date, string name, bool isPersonal)
            => new(date, name, PersonalDayTexts.DaysLeft(date.DayNumber - _today.DayNumber), isPersonal);
    }

    [RelayCommand]
    private void PreviousDay() => ShowSheet(Sheet.Date.AddDays(-1));

    [RelayCommand]
    private void NextDay() => ShowSheet(Sheet.Date.AddDays(1));

    [RelayCommand]
    private void SheetToday() => ShowSheet(_today);

    private void ShowSheet(DateOnly date)
    {
        if (date >= LunarMath.MinDate && date <= LunarMath.MaxDate) Sheet = new AlmanacDay(date);
    }

    // ---------- Trang 2: lịch tháng ----------

    [ObservableProperty]
    private IReadOnlyList<MonthCell> _cells = [];

    public IReadOnlyList<string> WeekHeaders => IsSundayFirst ? SundayFirst : MondayFirst;
    public string MonthTitle => $"Tháng {_month.Month}, {_month.Year}";
    public bool IsCurrentMonth => _month == FirstOfMonth(_today);

    /// <summary>Các tháng âm nằm trong tháng dương đang xem.</summary>
    public string MonthSubtitle
    {
        get
        {
            var first = LunarMath.FromSolar(_month);
            var last = LunarMath.FromSolar(_month.AddMonths(1).AddDays(-1));
            string from = MonthName(first), to = MonthName(last);
            if (first.Year != last.Year)
                return $"Tháng {from} {AlmanacDay.YearCanChi(first.Year)} đến tháng {to} {AlmanacDay.YearCanChi(last.Year)}";
            return $"Âm lịch: tháng {(from == to ? from : $"{from} đến {to}")} năm {AlmanacDay.YearCanChi(last.Year)}";

            static string MonthName(LunarDate d) => $"{d.Month}{(d.IsLeap ? " nhuận" : "")}";
        }
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasDetail))]
    [NotifyPropertyChangedFor(nameof(DetailRows))]
    private AlmanacDay? _detail;

    public bool HasDetail => Detail is not null;

    public IReadOnlyList<DetailRow> DetailRows => Detail is { } day ? BuildRows(day) : [];

    private bool IsSundayFirst => Settings.GetText(LunarCalendarDefinition.FirstDay) == "sunday";

    [RelayCommand]
    private void PreviousMonth() => ShowMonth(_month.AddMonths(-1));

    [RelayCommand]
    private void NextMonth() => ShowMonth(_month.AddMonths(1));

    [RelayCommand]
    private void CurrentMonth() => ShowMonth(FirstOfMonth(_today));

    [RelayCommand]
    private void OpenDay(MonthCell cell) => Detail = cell.Day;

    [RelayCommand]
    private void CloseDetail() => Detail = null;

    [RelayCommand]
    private void ShowDetailOnSheet()
    {
        if (Detail is null) return;
        ShowSheet(Detail.Date);
        PageIndex = SheetPage;
    }

    [RelayCommand]
    private void AddForDetail()
    {
        if (Detail is null) return;
        Editor = new PersonalDayEditor(null, Detail.Date, _today);
        PageIndex = ListPage;
    }

    private void ShowMonth(DateOnly month)
    {
        if (month < LunarMath.MinDate || month > LunarMath.MaxDate) return;
        _month = month;
        RefreshMonth();
    }

    private void RefreshMonth()
    {
        int lead = IsSundayFirst ? (int)_month.DayOfWeek : ((int)_month.DayOfWeek + 6) % 7;
        int days = DateTime.DaysInMonth(_month.Year, _month.Month);
        int count = (lead + days + 6) / 7 * 7;
        var start = _month.AddDays(-lead);
        Cells = [.. Enumerable.Range(0, count).Select(i => BuildCell(start.AddDays(i), isFirst: i == 0))];

        OnPropertyChanged(nameof(MonthTitle));
        OnPropertyChanged(nameof(MonthSubtitle));
        OnPropertyChanged(nameof(IsCurrentMonth));
    }

    private MonthCell BuildCell(DateOnly date, bool isFirst)
    {
        var day = new AlmanacDay(date);
        var personal = PersonalOn(date);
        // Mùng 1 và ô đầu tiên ghi kèm tháng để biết đang ở tháng âm nào
        var lunarText = day.Lunar.Day == 1 || isFirst ? $"{day.Lunar.Day}/{day.Lunar.Month}" : day.LunarDayText;
        var tip = string.Join("\n", new[] { $"Âm lịch {day.LunarDateText}", day.HolidaysText, personal }
            .Where(s => s.Length > 0));
        return new MonthCell(day, date == _today, date.Month != _month.Month, personal.Length > 0, lunarText, tip);
    }

    private List<DetailRow> BuildRows(AlmanacDay day)
    {
        var rows = new List<DetailRow>();
        Add("Của bạn", PersonalOn(day.Date));
        Add("Ngày lễ", day.HolidaysText);
        Add("Âm lịch", $"{day.Lunar.Day} {day.LunarMonthText.ToLower()}");
        Add("Can chi", $"Ngày {day.DayName}, tháng {day.MonthName}, năm {day.YearName}");
        Add("Trực", day.Officer);
        Add("Tiết khí", day.SolarTermText);
        Add("Nạp âm", day.NapAmText);
        Add("Xung", day.ClashText);
        Add("Kiêng", day.TabooText);
        return rows;

        void Add(string label, string value)
        {
            if (value.Length > 0) rows.Add(new DetailRow(label, value));
        }
    }

    // ---------- Trang 3: ngày tự thêm ----------

    [ObservableProperty]
    private IReadOnlyList<PersonalDayItem> _items = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEditing))]
    [NotifyPropertyChangedFor(nameof(IsListEmpty))]
    private PersonalDayEditor? _editor;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string _errorMessage = "";

    public bool IsEditing => Editor is not null;
    public bool IsListEmpty => _isLoaded && Items.Count == 0 && !IsEditing;
    public bool HasError => ErrorMessage.Length > 0;

    [RelayCommand]
    private void AddDay() => Editor = new PersonalDayEditor(null, null, _today);

    [RelayCommand]
    private void EditDay(PersonalDayItem item) => Editor = new PersonalDayEditor(item.Source, null, _today);

    [RelayCommand]
    private void CancelEdit() => Editor = null;

    [RelayCommand]
    private void SaveEdit()
    {
        if (Editor?.Build() is not { } day) return;
        if (TryStore(() => _store.Save(day), "Không lưu được")) Editor = null;
    }

    [RelayCommand]
    private void DeleteEdit()
    {
        if (Editor is not { SourceId: { } id } editor) return;
        if (!editor.IsConfirmingDelete)
        {
            editor.IsConfirmingDelete = true;
            return;
        }
        if (TryStore(() => _store.Delete(id), "Không xóa được")) Editor = null;
    }

    private bool TryStore(Action action, string failure)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Lịch âm: {failure}: {ex}");
            ErrorMessage = $"{failure}: {ex.Message}";
            return false;
        }
        Reload();
        return true;
    }

    private void Reload()
    {
        try
        {
            _personalDays = _store.GetAll();
            _isLoaded = true;
            ErrorMessage = "";
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Lịch âm: không đọc được ngày tự thêm: {ex}");
            ErrorMessage = $"Không đọc được ngày của bạn: {ex.Message}";
        }
        RefreshAll();
    }

    private void RefreshAll()
    {
        Items = [.. _personalDays.Select(BuildItem).OrderBy(i => i.Next).ThenBy(i => i.Title)];
        RefreshUpcoming();
        RefreshMonth();
        OnPropertyChanged(nameof(IsListEmpty));
        OnPropertyChanged(nameof(DetailRows));
        OnPropertyChanged(nameof(IsSheetToday));
        OnPropertyChanged(nameof(SheetPersonal));
        OnPropertyChanged(nameof(HasSheetPersonal));
        OnPropertyChanged(nameof(Reminder));
        OnPropertyChanged(nameof(HasReminder));
    }

    private PersonalDayItem BuildItem(PersonalDay day)
    {
        var next = PersonalDayRules.NextOccurrence(day, _today);
        var caption = $"{day.Day}/{day.Month} {(day.IsLunar ? "âm lịch" : "dương lịch")}";
        var count = PersonalDayRules.CountText(day, next);
        if (count.Length > 0) caption += $", {count}";
        int left = next.DayNumber - _today.DayNumber;
        return new PersonalDayItem(day, next, caption, PersonalDayTexts.DaysLeft(left), left == 0);
    }

    private string PersonalOn(DateOnly date) => string.Join("\n", _personalDays
        .Where(d => PersonalDayRules.OccursOn(d, date))
        .Select(d => $"{PersonalDayTexts.Icon(d.Kind)} {PersonalDayTexts.WithCount(d, date)}"));

    private static DateOnly FirstOfMonth(DateOnly date) => new(date.Year, date.Month, 1);
}
