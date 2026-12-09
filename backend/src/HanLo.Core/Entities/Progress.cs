namespace HanLo.Core.Entities;

public class AppUser
{
    public int Id { get; set; }
    public string Email { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public bool IntroDone { get; set; }
    public int DailyGoal { get; set; } = 30;
    public int Answers { get; set; }
    public int CorrectAnswers { get; set; }
}

/// <summary>Tiến độ một bài: 5 phần (Bài giảng, Từ mới, Ngữ pháp, Hội thoại, Luyện tập) lưu bằng bitmask.</summary>
public class LessonProgress
{
    public const int PartCount = 5;
    public const int AllParts = (1 << PartCount) - 1;

    public int UserId { get; set; }
    public string LessonId { get; set; } = "";
    public int Parts { get; set; }
    public int? Score { get; set; }
    public DateTime UpdatedAt { get; set; }

    public bool IsDone => Parts == AllParts;
    public int DoneCount => System.Numerics.BitOperations.PopCount((uint)Parts);
    public bool Has(int part) => (Parts & (1 << part)) != 0;

    public void Mark(int part)
    {
        if (part is < 0 or >= PartCount) throw new ArgumentOutOfRangeException(nameof(part));
        Parts |= 1 << part;
    }
}

/// <summary>Thẻ ôn tập của một người cho một từ.</summary>
public class ReviewCard
{
    public int UserId { get; set; }
    public int WordId { get; set; }
    public DateTime Due { get; set; }
    /// <summary>Khoảng cách ôn (ngày), có thể lẻ.</summary>
    public double Interval { get; set; }
    public double Ease { get; set; } = 2.5;
    public int Reps { get; set; }
    public int Lapses { get; set; }
    public Word? Word { get; set; }
}

/// <summary>Số lượt học trong một ngày: dùng cho mục tiêu ngày và chuỗi ngày liên tiếp.</summary>
public class StudyDay
{
    public int UserId { get; set; }
    public DateOnly Date { get; set; }
    public int Count { get; set; }
}
