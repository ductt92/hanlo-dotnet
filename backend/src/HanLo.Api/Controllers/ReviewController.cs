using HanLo.Api.Auth;
using HanLo.Api.Data;
using HanLo.Api.Infrastructure;
using HanLo.Api.Services;
using HanLo.Core.Entities;
using HanLo.Core.Learning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HanLo.Api.Controllers;

public record AddCardsRequest(string? LessonId, int[]? WordIds);
public record AddCardsResponse(int Added, int Total);
public record RateRequest(Rating Rating);
/// <summary>Thẻ đến hạn, kèm khoảng chờ (giây) nếu chấm từng mức: Quên / Khó / Nhớ / Dễ.</summary>
public record ReviewItemDto(WordDto Word, string LessonTitle, int Reps, int Lapses, double Interval, long[] PreviewSeconds);
public record ReviewQueueDto(int DueCount, IReadOnlyList<ReviewItemDto> Items);
public record RateResponse(DateTime Due, double Interval, int DueCount);
public record ReviewStatsDto(int Total, int Due, int Learning, int Mature, DateTime? NextDue);

[ApiController, Route("api/review"), Authorize]
public class ReviewController(HanLoDbContext db, IClock clock, ActivityService activity) : ControllerBase
{
    [HttpGet("queue")]
    public async Task<ReviewQueueDto> Queue(int limit = 20, CancellationToken ct = default)
    {
        var uid = User.RequiredUserId();
        var now = clock.UtcNow;
        var due = db.ReviewCards.Where(c => c.UserId == uid && c.Due <= now);
        var count = await due.CountAsync(ct);
        var cards = await due.OrderBy(c => c.Due).Take(Math.Clamp(limit, 1, 100))
            .Include(c => c.Word!).ThenInclude(w => w.Lesson).AsNoTracking().ToListAsync(ct);
        var toDto = ContentController.ToWordDto.Compile();
        var items = cards.Select(c => new ReviewItemDto(toDto(c.Word!), c.Word!.Lesson!.Title, c.Reps, c.Lapses, c.Interval,
            Enum.GetValues<Rating>().Select(r => (long)Srs.Preview(c, r, now).TotalSeconds).ToArray())).ToList();
        return new ReviewQueueDto(count, items);
    }

    [HttpPost("{wordId:int}")]
    public async Task<RateResponse> Rate(int wordId, RateRequest r, CancellationToken ct)
    {
        if (!Enum.IsDefined(r.Rating)) throw new BadRequestException("Mức chấm phải từ 1 đến 4.");
        var uid = User.RequiredUserId();
        var card = await db.ReviewCards.FindAsync([uid, wordId], ct) ?? throw new NotFoundException("Từ này chưa có trong thẻ ôn tập.");
        Srs.Apply(card, r.Rating, clock.UtcNow);
        await activity.AddAsync(uid, 1, ct);
        await db.SaveChangesAsync(ct);
        var dueCount = await db.ReviewCards.CountAsync(c => c.UserId == uid && c.Due <= clock.UtcNow, ct);
        return new RateResponse(card.Due, card.Interval, dueCount);
    }

    /// <summary>Thêm thẻ: cả bài (lessonId) hoặc vài từ (wordIds). Từ đã có thẻ thì bỏ qua.</summary>
    [HttpPost("cards")]
    public async Task<AddCardsResponse> Add(AddCardsRequest r, CancellationToken ct)
    {
        var uid = User.RequiredUserId();
        var ids = r.LessonId is not null
            ? await db.Words.Where(w => w.LessonId == r.LessonId).Select(w => w.Id).ToListAsync(ct)
            : await db.Words.Where(w => (r.WordIds ?? Array.Empty<int>()).Contains(w.Id)).Select(w => w.Id).ToListAsync(ct);
        if (ids.Count == 0) throw new NotFoundException("Không có từ nào để thêm.");

        var existing = await db.ReviewCards.Where(c => c.UserId == uid && ids.Contains(c.WordId)).Select(c => c.WordId).ToListAsync(ct);
        var now = clock.UtcNow;
        var added = ids.Except(existing).Select(id => new ReviewCard { UserId = uid, WordId = id, Due = now }).ToList();
        db.ReviewCards.AddRange(added);
        await db.SaveChangesAsync(ct);
        return new AddCardsResponse(added.Count, await db.ReviewCards.CountAsync(c => c.UserId == uid, ct));
    }

    [HttpDelete("{wordId:int}")]
    public async Task<IActionResult> Remove(int wordId, CancellationToken ct)
    {
        var uid = User.RequiredUserId();
        var n = await db.ReviewCards.Where(c => c.UserId == uid && c.WordId == wordId).ExecuteDeleteAsync(ct);
        return n == 0 ? throw new NotFoundException("Không có thẻ này.") : NoContent();
    }

    [HttpGet("stats")]
    public async Task<ReviewStatsDto> Stats(CancellationToken ct)
    {
        var uid = User.RequiredUserId();
        var now = clock.UtcNow;
        var q = db.ReviewCards.Where(c => c.UserId == uid);
        var s = await q.GroupBy(_ => 1).Select(g => new
        {
            Total = g.Count(),
            Due = g.Count(c => c.Due <= now),
            Learning = g.Count(c => c.Interval < 21),
            Mature = g.Count(c => c.Interval >= 21),
        }).FirstOrDefaultAsync(ct);
        var next = await q.Where(c => c.Due > now).OrderBy(c => c.Due).Select(c => (DateTime?)c.Due).FirstOrDefaultAsync(ct);
        return new ReviewStatsDto(s?.Total ?? 0, s?.Due ?? 0, s?.Learning ?? 0, s?.Mature ?? 0, next);
    }
}
