namespace HanLo.Api.Services;

/// <summary>Giờ hệ thống và "hôm nay" theo giờ Việt Nam (mục tiêu ngày, chuỗi ngày). Tách ra để test cố định được thời gian.</summary>
public interface IClock
{
    DateTime UtcNow { get; }
    DateOnly Today { get; }
}

public class SystemClock : IClock
{
    private static readonly TimeZoneInfo Vn = Find();
    public DateTime UtcNow => DateTime.UtcNow;
    public DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(UtcNow, Vn));

    private static TimeZoneInfo Find()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh"); }
        catch { return TimeZoneInfo.CreateCustomTimeZone("ICT", TimeSpan.FromHours(7), "ICT", "ICT"); }
    }
}
