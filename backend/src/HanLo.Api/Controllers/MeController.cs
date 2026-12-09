using HanLo.Api.Auth;
using HanLo.Api.Data;
using HanLo.Api.Infrastructure;
using HanLo.Api.Services;
using HanLo.Core.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HanLo.Api.Controllers;

public record NextLessonDto(string Id, int Level, int No, string Title, string Zh);
public record SummaryDto(UserDto User, int Today, int Goal, int Streak, int DueCards, int TotalCards, int Answers, int Accuracy,
    int LessonsDone, NextLessonDto? NextLesson);
public record SettingsRequest(string? DisplayName, int? DailyGoal);

[ApiController, Route("api/me"), Authorize]
public class MeController(HanLoDbContext db, ActivityService activity, IClock clock) : ControllerBase
{
    /// <summary>Số liệu cho trang Lộ trình: mục tiêu hôm nay, chuỗi ngày, thẻ đến hạn, bài nên học tiếp.</summary>
    [HttpGet("summary")]
    public async Task<SummaryDto> Summary(CancellationToken ct)
    {
        var uid = User.RequiredUserId();
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == uid, ct) ?? throw new UnauthorizedAccessException();
        var now = clock.UtcNow;
        var due = await db.ReviewCards.CountAsync(c => c.UserId == uid && c.Due <= now, ct);
        var cards = await db.ReviewCards.CountAsync(c => c.UserId == uid, ct);
        var done = await db.LessonProgress.CountAsync(p => p.UserId == uid && p.Parts == LessonProgress.AllParts, ct);
        var next = await db.Lessons
            .Where(l => !db.LessonProgress.Any(p => p.UserId == uid && p.LessonId == l.Id && p.Parts == LessonProgress.AllParts))
            .OrderBy(l => l.LevelNumber).ThenBy(l => l.No)
            .Select(l => new NextLessonDto(l.Id, l.LevelNumber, l.No, l.Title, l.Zh)).FirstOrDefaultAsync(ct);
        var accuracy = user.Answers == 0 ? 0 : (int)Math.Round(100.0 * user.CorrectAnswers / user.Answers);
        return new SummaryDto(AuthController.ToDto(user), await activity.TodayAsync(uid, ct), user.DailyGoal,
            await activity.StreakAsync(uid, ct), due, cards, user.Answers, accuracy, done, next);
    }

    [HttpPut("settings")]
    public async Task<UserDto> Settings(SettingsRequest r, CancellationToken ct)
    {
        var user = await db.Users.FindAsync([User.RequiredUserId()], ct) ?? throw new UnauthorizedAccessException();
        if (r.DailyGoal is int g)
        {
            if (g is < 5 or > 500) throw new BadRequestException("Mục tiêu ngày từ 5 đến 500 lượt.");
            user.DailyGoal = g;
        }
        if (!string.IsNullOrWhiteSpace(r.DisplayName)) user.DisplayName = r.DisplayName.Trim()[..Math.Min(100, r.DisplayName.Trim().Length)];
        await db.SaveChangesAsync(ct);
        return AuthController.ToDto(user);
    }

    /// <summary>Xong phần Nhập môn (Cấp 0).</summary>
    [HttpPost("intro-done")]
    public async Task<UserDto> IntroDone(CancellationToken ct)
    {
        var user = await db.Users.FindAsync([User.RequiredUserId()], ct) ?? throw new UnauthorizedAccessException();
        user.IntroDone = true;
        await db.SaveChangesAsync(ct);
        return AuthController.ToDto(user);
    }
}
