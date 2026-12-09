using HanLo.Api.Data;
using HanLo.Core.Learning;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HanLo.Api.Controllers;

public record DictItemDto(WordDto Word, string LessonTitle);
public record DictResultDto(int Total, int Page, int PageSize, IReadOnlyList<DictItemDto> Items);

[ApiController, Route("api/dict")]
public class DictController(HanLoDbContext db) : ControllerBase
{
    /// <summary>
    /// Tra từ bằng chữ Hán, pinyin (có hay không dấu, "nihao" hay "nǐ hǎo") hoặc nghĩa tiếng Việt / Hán Việt.
    /// Kết quả khớp đúng đứng trước, rồi khớp đầu, rồi chứa; cùng mức thì cấp thấp trước.
    /// </summary>
    [HttpGet]
    public async Task<DictResultDto> Search(string? q, int? level, int page = 1, int pageSize = 20, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var query = db.Words.AsNoTracking();
        if (level is int lv) query = query.Where(w => w.LevelNumber == lv);

        var term = (q ?? "").Trim();
        IOrderedQueryable<Core.Entities.Word> ordered;
        if (term.Length == 0)
            ordered = query.OrderBy(w => w.LevelNumber).ThenBy(w => w.LessonId).ThenBy(w => w.Order);
        else if (PinyinText.HasHanzi(term))
        {
            query = query.Where(w => w.Hanzi.Contains(term));
            ordered = query.OrderBy(w => w.Hanzi == term ? 0 : w.Hanzi.StartsWith(term) ? 1 : 2).ThenBy(w => w.Hanzi.Length).ThenBy(w => w.LevelNumber);
        }
        else
        {
            var plain = PinyinText.Plain(term);
            var lower = term.ToLower();
            query = query.Where(w => (plain != "" && w.PinyinPlain.StartsWith(plain)) || w.Meaning.ToLower().Contains(lower) || w.HanViet.ToLower().Contains(lower));
            // Khớp đúng pinyin / nghĩa / Hán Việt trước, rồi khớp đầu, rồi chỉ chứa
            ordered = query.OrderBy(w =>
                    w.PinyinPlain == plain ? 0 :
                    w.Meaning.ToLower() == lower ? 1 :
                    w.HanViet.ToLower() == lower ? 2 :
                    w.PinyinPlain.StartsWith(plain) ? 3 :
                    w.Meaning.ToLower().StartsWith(lower) ? 4 : 5)
                .ThenBy(w => w.Hanzi.Length).ThenBy(w => w.LevelNumber);
        }

        var total = await query.CountAsync(ct);
        var items = await ordered.Skip((page - 1) * pageSize).Take(pageSize)
            .Select(w => new DictItemDto(new WordDto(w.Id, w.LessonId, w.LevelNumber, w.Hanzi, w.Pinyin, w.HanViet, w.Meaning,
                w.Example, w.ExamplePinyin, w.ExampleMeaning), w.Lesson!.Title))
            .ToListAsync(ct);
        return new DictResultDto(total, page, pageSize, items);
    }
}
