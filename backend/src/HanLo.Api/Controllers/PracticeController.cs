using HanLo.Api.Auth;
using HanLo.Api.Data;
using HanLo.Api.Infrastructure;
using HanLo.Api.Services;
using HanLo.Core.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HanLo.Api.Controllers;

/// <summary>Loại câu: meaning (xem chữ chọn nghĩa), hanzi (xem nghĩa chọn chữ), pinyin (xem chữ chọn pinyin), listen (nghe chọn chữ).</summary>
public record QuestionDto(string Type, int WordId, string Hanzi, string Pinyin, string Meaning, IReadOnlyList<string> Options, int Answer);
public record PracticeResultRequest(string? LessonId, int Correct, int Total);
public record PracticeResultResponse(int Score, int Answers, int CorrectAnswers);

[ApiController, Route("api/practice")]
public class PracticeController(HanLoDbContext db, ActivityService activity, IClock clock) : ControllerBase
{
    private static readonly string[] Types = ["meaning", "hanzi", "pinyin", "listen"];

    /// <summary>Sinh bộ câu hỏi trắc nghiệm từ một bài hoặc một cấp; phương án nhiễu lấy cùng cấp.</summary>
    [HttpGet]
    public async Task<IReadOnlyList<QuestionDto>> Get(string? lessonId, int? level, int count = 10, int? seed = null, CancellationToken ct = default)
    {
        if (lessonId is null && level is null) throw new BadRequestException("Cần lessonId hoặc level.");
        count = Math.Clamp(count, 1, 50);
        var rnd = seed is int s ? new Random(s) : Random.Shared;

        var pool = lessonId is not null ? db.Words.Where(w => w.LessonId == lessonId) : db.Words.Where(w => w.LevelNumber == level);
        // Lấy Id rồi chọn ngẫu nhiên trong bộ nhớ: chạy giống nhau trên SQL Server và SQLite
        var ids = await pool.Select(w => w.Id).ToListAsync(ct);
        if (ids.Count == 0) throw new NotFoundException("Không có từ để luyện.");
        var pick = ids.OrderBy(_ => rnd.Next()).Take(count).ToList();
        var words = await db.Words.AsNoTracking().Where(w => pick.Contains(w.Id)).ToListAsync(ct);

        var lv = words[0].LevelNumber;
        var distractorIds = (await db.Words.Where(w => w.LevelNumber == lv).Select(w => w.Id).ToListAsync(ct))
            .OrderBy(_ => rnd.Next()).Take(120).ToList();
        var distractors = await db.Words.AsNoTracking().Where(w => distractorIds.Contains(w.Id)).ToListAsync(ct);

        return words.OrderBy(_ => rnd.Next()).Select((w, i) => Build(w, Types[i % Types.Length], distractors, rnd)).ToList();
    }

    internal static QuestionDto Build(Word w, string type, IReadOnlyList<Word> pool, Random rnd)
    {
        Func<Word, string> field = type switch { "meaning" => x => x.Meaning, "pinyin" => x => x.Pinyin, _ => x => x.Hanzi };
        var correct = field(w);
        var wrong = pool.Where(x => x.Id != w.Id).Select(field)
            .Where(v => !string.IsNullOrWhiteSpace(v) && v != correct).Distinct().OrderBy(_ => rnd.Next()).Take(3).ToList();
        var options = wrong.Append(correct).OrderBy(_ => rnd.Next()).ToList();
        return new QuestionDto(type, w.Id, w.Hanzi, w.Pinyin, w.Meaning, options, options.IndexOf(correct));
    }

    /// <summary>Ghi kết quả một lượt luyện: cộng thống kê, lượt học trong ngày; có lessonId thì lưu điểm và xong phần Luyện tập.</summary>
    [HttpPost("result"), Authorize]
    public async Task<PracticeResultResponse> Result(PracticeResultRequest r, CancellationToken ct)
    {
        if (r.Total <= 0 || r.Correct < 0 || r.Correct > r.Total) throw new BadRequestException("Kết quả không hợp lệ.");
        var uid = User.RequiredUserId();
        var user = await db.Users.FindAsync([uid], ct) ?? throw new UnauthorizedAccessException();
        user.Answers += r.Total;
        user.CorrectAnswers += r.Correct;
        await activity.AddAsync(uid, r.Total, ct);

        var score = (int)Math.Round(100.0 * r.Correct / r.Total);
        if (r.LessonId is not null)
        {
            if (!await db.Lessons.AnyAsync(l => l.Id == r.LessonId, ct)) throw new NotFoundException($"Không có bài {r.LessonId}.");
            var p = await db.LessonProgress.FindAsync([uid, r.LessonId], ct);
            if (p is null) db.LessonProgress.Add(p = new LessonProgress { UserId = uid, LessonId = r.LessonId });
            p.Score = Math.Max(p.Score ?? 0, score);
            p.Mark(4);
            p.UpdatedAt = clock.UtcNow;
        }
        await db.SaveChangesAsync(ct);
        return new PracticeResultResponse(score, user.Answers, user.CorrectAnswers);
    }
}
