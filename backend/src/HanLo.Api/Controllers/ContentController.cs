using HanLo.Api.Auth;
using HanLo.Api.Data;
using HanLo.Api.Infrastructure;
using HanLo.Core.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HanLo.Api.Controllers;

public record LevelDto(int Number, string Hanzi, string Name, string Summary, string Stage, int? Words, int? Grammar, int? Characters,
    string? Source, int LessonCount, int DoneCount);
public record LessonSummaryDto(string Id, int Level, int No, string Title, string Zh, string Tag, int WordCount, int GrammarCount,
    int PartsDone, int? Score);
public record LevelDetailDto(LevelDto Level, IReadOnlyList<LessonSummaryDto> Lessons);
public record WordDto(int Id, string LessonId, int Level, string Hanzi, string Pinyin, string HanViet, string Meaning,
    string Example, string ExamplePinyin, string ExampleMeaning);
public record GrammarDto(string Title, IReadOnlyList<string> Formula, int? KeyIndex, string Note, IReadOnlyList<Sentence> Examples);
public record DialogDto(string Title, IReadOnlyList<DialogLine> Lines);
public record ProgressDto(bool[] Parts, int? Score, int CardsAdded);
public record LessonDto(string Id, int Level, int No, string Title, string Zh, IReadOnlyList<string> Goals, Lecture Lecture,
    IReadOnlyList<WordDto> Words, IReadOnlyList<GrammarDto> Grammar, IReadOnlyList<DialogDto> Dialogs,
    string? PrevId, string? NextId, ProgressDto? Progress);

[ApiController, Route("api")]
public class ContentController(HanLoDbContext db) : ControllerBase
{
    internal static readonly System.Linq.Expressions.Expression<Func<Word, WordDto>> ToWordDto = w =>
        new WordDto(w.Id, w.LessonId, w.LevelNumber, w.Hanzi, w.Pinyin, w.HanViet, w.Meaning, w.Example, w.ExamplePinyin, w.ExampleMeaning);

    /// <summary>Các cấp, số bài và số bài người dùng đã xong (nếu đã đăng nhập).</summary>
    [HttpGet("levels")]
    public async Task<IReadOnlyList<LevelDto>> Levels(CancellationToken ct)
    {
        var uid = User.UserId();
        var counts = await db.Lessons.GroupBy(l => l.LevelNumber).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N, ct);
        var done = uid is null ? [] : await db.LessonProgress
            .Where(p => p.UserId == uid && p.Parts == LessonProgress.AllParts)
            .Join(db.Lessons, p => p.LessonId, l => l.Id, (p, l) => l.LevelNumber)
            .GroupBy(n => n).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N, ct);
        var levels = await db.Levels.AsNoTracking().OrderBy(l => l.Number).ToListAsync(ct);
        return levels.Select(l => ToDto(l, counts.GetValueOrDefault(l.Number), done.GetValueOrDefault(l.Number))).ToList();
    }

    [HttpGet("levels/{n:int}")]
    public async Task<LevelDetailDto> Level(int n, CancellationToken ct)
    {
        var level = await db.Levels.AsNoTracking().FirstOrDefaultAsync(l => l.Number == n, ct) ?? throw new NotFoundException($"Không có cấp {n}.");
        var uid = User.UserId() ?? 0;
        var lessons = await db.Lessons.AsNoTracking().Where(l => l.LevelNumber == n).OrderBy(l => l.No)
            .Select(l => new
            {
                l.Id, l.No, l.Title, l.Zh,
                Tag = l.GrammarPoints.OrderBy(g => g.Order).Select(g => g.Title).FirstOrDefault(),
                Words = l.Words.Count, Grammar = l.GrammarPoints.Count,
                Progress = db.LessonProgress.Where(p => p.UserId == uid && p.LessonId == l.Id).Select(p => new { p.Parts, p.Score }).FirstOrDefault()
            }).ToListAsync(ct);
        var items = lessons.Select(l => new LessonSummaryDto(l.Id, n, l.No, l.Title, l.Zh, l.Tag ?? "", l.Words, l.Grammar,
            System.Numerics.BitOperations.PopCount((uint)(l.Progress?.Parts ?? 0)), l.Progress?.Score)).ToList();
        return new LevelDetailDto(ToDto(level, items.Count, items.Count(i => i.PartsDone == LessonProgress.PartCount)), items);
    }

    [HttpGet("lessons/{id}")]
    public async Task<LessonDto> Lesson(string id, CancellationToken ct)
    {
        var l = await db.Lessons.AsNoTracking().AsSplitQuery()
            .Include(x => x.Words).Include(x => x.GrammarPoints).Include(x => x.Dialogs)
            .FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException($"Không có bài {id}.");

        // Bài trước / sau theo (cấp, số bài), chỉ lấy Id
        var prev = await db.Lessons.Where(x => x.LevelNumber < l.LevelNumber || (x.LevelNumber == l.LevelNumber && x.No < l.No))
            .OrderByDescending(x => x.LevelNumber).ThenByDescending(x => x.No).Select(x => x.Id).FirstOrDefaultAsync(ct);
        var next = await db.Lessons.Where(x => x.LevelNumber > l.LevelNumber || (x.LevelNumber == l.LevelNumber && x.No > l.No))
            .OrderBy(x => x.LevelNumber).ThenBy(x => x.No).Select(x => x.Id).FirstOrDefaultAsync(ct);

        ProgressDto? progress = null;
        if (User.UserId() is int uid)
        {
            var p = await db.LessonProgress.AsNoTracking().FirstOrDefaultAsync(x => x.UserId == uid && x.LessonId == id, ct);
            var wordIds = l.Words.Select(w => w.Id).ToList();
            var cards = await db.ReviewCards.CountAsync(c => c.UserId == uid && wordIds.Contains(c.WordId), ct);
            progress = new ProgressDto(Enumerable.Range(0, LessonProgress.PartCount).Select(i => p?.Has(i) ?? false).ToArray(), p?.Score, cards);
        }

        var compiled = ToWordDto.Compile();
        return new LessonDto(l.Id, l.LevelNumber, l.No, l.Title, l.Zh, l.Goals, l.Lecture,
            l.Words.OrderBy(w => w.Order).Select(compiled).ToList(),
            l.GrammarPoints.OrderBy(g => g.Order).Select(g => new GrammarDto(g.Title, g.Formula, g.KeyIndex, g.Note, g.Examples)).ToList(),
            l.Dialogs.OrderBy(d => d.Order).Select(d => new DialogDto(d.Title, d.Lines)).ToList(),
            prev, next, progress);
    }

    /// <summary>Đánh dấu xong một phần của bài: 0 Bài giảng, 1 Từ mới, 2 Ngữ pháp, 3 Hội thoại, 4 Luyện tập.</summary>
    [HttpPost("lessons/{id}/parts/{part:int}"), Authorize]
    public async Task<ProgressDto> MarkPart(string id, int part, [FromServices] Services.IClock clock, CancellationToken ct)
    {
        if (part is < 0 or >= LessonProgress.PartCount) throw new BadRequestException("Phần bài học không hợp lệ.");
        if (!await db.Lessons.AnyAsync(l => l.Id == id, ct)) throw new NotFoundException($"Không có bài {id}.");
        var uid = User.RequiredUserId();
        var p = await db.LessonProgress.FindAsync([uid, id], ct);
        if (p is null) db.LessonProgress.Add(p = new LessonProgress { UserId = uid, LessonId = id });
        p.Mark(part);
        p.UpdatedAt = clock.UtcNow;
        await db.SaveChangesAsync(ct);
        return new ProgressDto(Enumerable.Range(0, LessonProgress.PartCount).Select(p.Has).ToArray(), p.Score, 0);
    }

    /// <summary>Bảng âm tiết pinyin (nguyên file pinyin.json của bản React).</summary>
    [HttpGet("pinyin"), ResponseCache(Duration = 86400)]
    public IActionResult Pinyin([FromServices] ContentPaths paths) =>
        PhysicalFile(Path.Combine(paths.DataDir, "pinyin.json"), "application/json; charset=utf-8");

    private static LevelDto ToDto(Level l, int lessons, int done) =>
        new(l.Number, l.Hanzi, l.Name, l.Summary, l.Stage, l.Words, l.Grammar, l.Characters, l.Source, lessons, done);
}

public record ContentPaths(string DataDir);
