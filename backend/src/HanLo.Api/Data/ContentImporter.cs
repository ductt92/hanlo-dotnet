using System.Diagnostics;
using System.Text.Json;
using HanLo.Core.Entities;
using HanLo.Core.Learning;
using Microsoft.EntityFrameworkCore;

namespace HanLo.Api.Data;

/// <summary>
/// Nạp nội dung bài học từ các file JSON của bản React (data/lessons*.json) vào DB ở lần chạy đầu.
/// Mỗi từ trong JSON là mảng [chữ Hán, pinyin, Hán Việt, nghĩa, ví dụ (tách bằng |), pinyin ví dụ, nghĩa ví dụ].
/// </summary>
public class ContentImporter(HanLoDbContext db, ILogger<ContentImporter> logger)
{
    public static readonly Level[] LevelSeed =
    [
        new() { Number = 0, Hanzi = "零", Name = "Cấp 0 · Nhập môn", Summary = "Pinyin, 4 thanh điệu, nét cơ bản", Stage = "Sơ cấp" },
        new() { Number = 1, Hanzi = "一", Name = "Cấp 1", Summary = "Chào hỏi, gia đình, thời gian, mua sắm, ăn uống", Words = 300, Grammar = 40, Source = "新HSK教程 1", Stage = "Sơ cấp" },
        new() { Number = 2, Hanzi = "二", Name = "Cấp 2", Summary = "Đi lại, du lịch, sở thích, so sánh, thời tiết", Words = 500, Grammar = 45, Source = "新HSK教程 2", Stage = "Sơ cấp" },
        new() { Number = 3, Hanzi = "三", Name = "Cấp 3", Summary = "Nhà ở, mua sắm, sức khỏe, đi lại, học tập, công việc", Words = 2245, Grammar = 81, Characters = 900, Source = "等级标准 2021", Stage = "Sơ cấp" },
        new() { Number = 4, Hanzi = "四", Name = "Cấp 4", Summary = "Quan hệ xã hội, văn hóa, cảm xúc", Words = 3245, Grammar = 76, Characters = 1200, Source = "等级标准 2021", Stage = "Trung cấp" },
        new() { Number = 5, Hanzi = "五", Name = "Cấp 5", Summary = "Kinh tế, môi trường, truyền thông", Words = 4316, Grammar = 71, Characters = 1500, Source = "等级标准 2021", Stage = "Trung cấp" },
        new() { Number = 6, Hanzi = "六", Name = "Cấp 6", Summary = "Khoa học, chính sách, bình luận", Words = 5456, Grammar = 67, Characters = 1800, Source = "等级标准 2021", Stage = "Trung cấp" },
        new() { Number = 7, Hanzi = "七–九", Name = "Cấp 7–9", Summary = "Học thuật, văn học, biên phiên dịch", Words = 11092, Grammar = 148, Characters = 3000, Source = "等级标准 2021", Stage = "Cao cấp" },
    ];

    public async Task<int> ImportIfEmptyAsync(string dataDir, CancellationToken ct = default)
    {
        if (await db.Lessons.AnyAsync(ct)) return 0;
        var sw = Stopwatch.StartNew();

        if (!await db.Levels.AnyAsync(ct)) db.Levels.AddRange(LevelSeed.Select(l => new Level
        {
            Number = l.Number, Hanzi = l.Hanzi, Name = l.Name, Summary = l.Summary, Words = l.Words, Grammar = l.Grammar,
            Characters = l.Characters, Source = l.Source, Stage = l.Stage
        }));

        var files = Directory.GetFiles(dataDir, "lessons*.json").OrderBy(f => f, StringComparer.Ordinal).ToList();
        if (files.Count == 0) throw new FileNotFoundException($"Không thấy data/lessons*.json trong {dataDir}");

        var lessons = new List<Lesson>();
        foreach (var file in files)
        {
            await using var fs = File.OpenRead(file);
            using var doc = await JsonDocument.ParseAsync(fs, cancellationToken: ct);
            lessons.AddRange(doc.RootElement.EnumerateArray().Select(ParseLesson));
        }

        // Thêm theo từng cấp để mỗi lần SaveChanges không quá lớn
        db.ChangeTracker.AutoDetectChangesEnabled = false;
        foreach (var group in lessons.GroupBy(l => l.LevelNumber).OrderBy(g => g.Key))
        {
            db.Lessons.AddRange(group);
            await db.SaveChangesAsync(ct);
            db.ChangeTracker.Clear();
        }
        db.ChangeTracker.AutoDetectChangesEnabled = true;

        logger.LogInformation("Đã nạp {Lessons} bài, {Words} từ trong {Ms} ms", lessons.Count, lessons.Sum(l => l.Words.Count), sw.ElapsedMilliseconds);
        return lessons.Count;
    }

    public static Lesson ParseLesson(JsonElement e)
    {
        var id = e.GetProperty("id").GetString()!;
        var lv = e.GetProperty("lv").GetInt32();
        var lesson = new Lesson
        {
            Id = id,
            LevelNumber = lv,
            No = e.GetProperty("no").GetInt32(),
            Title = Str(e, "title"),
            Zh = Str(e, "zh"),
            Goals = Arr(e, "goal").Select(x => x.GetString() ?? "").ToList(),
        };

        if (e.TryGetProperty("lecture", out var lec) && lec.ValueKind == JsonValueKind.Object)
            lesson.Lecture = new Lecture { Intro = Str(lec, "intro"), Outro = Str(lec, "outro"), Tips = Arr(lec, "tips").Select(t => t.GetString() ?? "").ToList() };

        var order = 0;
        var seen = new HashSet<string>();
        foreach (var w in Arr(e, "words"))
        {
            var a = w.EnumerateArray().Select(x => x.ValueKind == JsonValueKind.String ? x.GetString()! : "").ToArray();
            string At(int i) => i < a.Length ? a[i] : "";
            if (!seen.Add(At(0))) continue; // cùng chữ hai lần trong một bài thì giữ lần đầu
            lesson.Words.Add(new Word
            {
                LessonId = id, LevelNumber = lv, Order = order++,
                Hanzi = At(0), Pinyin = At(1), PinyinPlain = PinyinText.Plain(At(1)), HanViet = At(2), Meaning = At(3),
                Example = At(4), ExamplePinyin = At(5), ExampleMeaning = At(6)
            });
        }

        order = 0;
        foreach (var g in Arr(e, "grammar"))
        {
            lesson.GrammarPoints.Add(new GrammarPoint
            {
                LessonId = id, Order = order++,
                Title = Str(g, "title"),
                Note = Str(g, "note"),
                KeyIndex = g.TryGetProperty("key", out var k) && k.ValueKind == JsonValueKind.Number ? k.GetInt32() : null,
                Formula = Arr(g, "formula").Select(x => x.GetString() ?? "").ToList(),
                Examples = Arr(g, "ex").Select(x => ToSentence(x)).ToList(),
            });
        }

        order = 0;
        foreach (var d in Arr(e, "dialogs"))
        {
            lesson.Dialogs.Add(new Dialog
            {
                LessonId = id, Order = order++,
                Title = Str(d, "title"),
                Lines = Arr(d, "lines").Select(l =>
                {
                    var a = l.EnumerateArray().Select(x => x.GetString() ?? "").ToArray();
                    return new DialogLine { Speaker = a.ElementAtOrDefault(0) ?? "", Zh = a.ElementAtOrDefault(1) ?? "", Py = a.ElementAtOrDefault(2) ?? "", Vi = a.ElementAtOrDefault(3) ?? "" };
                }).ToList()
            });
        }
        return lesson;
    }

    private static Sentence ToSentence(JsonElement x)
    {
        var a = x.EnumerateArray().Select(v => v.GetString() ?? "").ToArray();
        return new Sentence { Zh = a.ElementAtOrDefault(0) ?? "", Py = a.ElementAtOrDefault(1) ?? "", Vi = a.ElementAtOrDefault(2) ?? "" };
    }

    private static string Str(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString()! : "";

    private static IEnumerable<JsonElement> Arr(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Array ? v.EnumerateArray() : [];
}
