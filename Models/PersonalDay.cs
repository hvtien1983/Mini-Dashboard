namespace MiniDashboard.Models;

// Lưu trong DB theo số: chỉ thêm giá trị mới ở cuối
public enum PersonalDayKind
{
    Memorial = 0,      // giỗ
    Birthday = 1,
    Anniversary = 2,   // kỷ niệm
    Other = 3
}

/// <summary>Ngày người dùng tự thêm, lặp lại hằng năm theo âm lịch hoặc dương lịch.</summary>
public class PersonalDay : EntityBase
{
    public const int MaxTitleLength = 100;

    public string Title { get; set; } = "";
    public PersonalDayKind Kind { get; set; }
    public bool IsLunar { get; set; }
    public int Day { get; set; }
    public int Month { get; set; }

    /// <summary>Năm gốc (năm mất, năm sinh, năm cưới...), theo cùng loại lịch với Day và Month.</summary>
    public int? Year { get; set; }

    public string Note { get; set; } = "";
}
