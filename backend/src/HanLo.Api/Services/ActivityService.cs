using HanLo.Api.Data;
using HanLo.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace HanLo.Api.Services;

/// <summary>Ghi lượt học trong ngày, tính chuỗi ngày liên tiếp.</summary>
public class ActivityService(HanLoDbContext db, IClock clock)
{
    /// <summary>Cộng n lượt cho hôm nay (chưa SaveChanges: để chung transaction với thao tác gọi nó).</summary>
    public async Task AddAsync(int userId, int n = 1, CancellationToken ct = default)
    {
        var today = clock.Today;
        var day = await db.StudyDays.FindAsync([userId, today], ct);
        if (day is null) db.StudyDays.Add(new StudyDay { UserId = userId, Date = today, Count = n });
        else day.Count += n;
    }

    public async Task<int> TodayAsync(int userId, CancellationToken ct = default) =>
        await db.StudyDays.Where(d => d.UserId == userId && d.Date == clock.Today).Select(d => d.Count).FirstOrDefaultAsync(ct);

    /// <summary>Số ngày học liên tiếp tính đến hôm nay (hôm nay chưa học thì tính đến hôm qua, như bản React).</summary>
    public async Task<int> StreakAsync(int userId, CancellationToken ct = default)
    {
        var from = clock.Today.AddDays(-400);
        var days = (await db.StudyDays.Where(d => d.UserId == userId && d.Date >= from).Select(d => d.Date).ToListAsync(ct)).ToHashSet();
        return Streak(days, clock.Today);
    }

    public static int Streak(IReadOnlySet<DateOnly> days, DateOnly today)
    {
        var d = days.Contains(today) ? today : today.AddDays(-1);
        var n = 0;
        while (days.Contains(d)) { n++; d = d.AddDays(-1); }
        return n;
    }
}
