using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace HanLo.Tests;

/// <summary>Chạy API thật trong bộ nhớ, SQLite file tạm, nạp toàn bộ data/lessons*.json của repo.</summary>
public class ApiFactory : WebApplicationFactory<Program>
{
    private readonly string _db = Path.Combine(Path.GetTempPath(), $"hanlo-test-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder b)
    {
        b.UseEnvironment("Testing");
        b.UseSetting("Database:Provider", "Sqlite");
        b.UseSetting("ConnectionStrings:Sqlite", $"Data Source={_db}");
        b.UseSetting("Sync:AppSecret", SyncTests.Secret);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        File.Delete(_db);
    }
}

public class ApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private async Task<HttpClient> NewUserAsync()
    {
        var c = factory.CreateClient();
        var res = await c.PostAsJsonAsync("/api/auth/register", new { email = $"u{Guid.NewGuid():N}@test.local", password = "secret123" });
        res.StatusCode.Should().Be(HttpStatusCode.Created);
        var token = (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return c;
    }

    [Fact]
    public async Task All_340_lessons_are_imported()
    {
        var levels = await factory.CreateClient().GetFromJsonAsync<JsonElement>("/api/levels");
        levels.EnumerateArray().Sum(l => l.GetProperty("lessonCount").GetInt32()).Should().Be(340);
    }

    [Fact]
    public async Task Lesson_has_words_grammar_dialogs_and_neighbours()
    {
        var l = await factory.CreateClient().GetFromJsonAsync<JsonElement>("/api/lessons/3-1");
        l.GetProperty("words").GetArrayLength().Should().BeGreaterThan(0);
        l.GetProperty("grammar").GetArrayLength().Should().BeGreaterThan(0);
        l.GetProperty("dialogs").GetArrayLength().Should().BeGreaterThan(0);
        l.GetProperty("prevId").GetString().Should().Be("2-15");
        l.GetProperty("nextId").GetString().Should().Be("3-2");
    }

    [Fact]
    public async Task Unknown_lesson_is_404_problem_details()
    {
        var res = await factory.CreateClient().GetAsync("/api/lessons/9-99");
        res.StatusCode.Should().Be(HttpStatusCode.NotFound);
        res.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
    }

    [Theory]
    [InlineData("nihao", "你好")]
    [InlineData("nǐ hǎo", "你好")]
    [InlineData("你好", "你好")]
    [InlineData("cảm ơn", "谢谢")]
    public async Task Dictionary_puts_best_match_first(string q, string expected)
    {
        var d = await factory.CreateClient().GetFromJsonAsync<JsonElement>($"/api/dict?q={Uri.EscapeDataString(q)}");
        d.GetProperty("items")[0].GetProperty("word").GetProperty("hanzi").GetString().Should().Be(expected);
    }

    [Fact]
    public async Task Practice_questions_have_four_options_with_correct_answer()
    {
        var qs = await factory.CreateClient().GetFromJsonAsync<JsonElement>("/api/practice?lessonId=1-1&count=8&seed=42");
        qs.GetArrayLength().Should().Be(8);
        foreach (var q in qs.EnumerateArray())
        {
            var options = q.GetProperty("options").EnumerateArray().Select(o => o.GetString()).ToList();
            options.Should().HaveCount(4).And.OnlyHaveUniqueItems();
            var answer = options[q.GetProperty("answer").GetInt32()];
            var field = q.GetProperty("type").GetString() switch { "meaning" => "meaning", "pinyin" => "pinyin", _ => "hanzi" };
            answer.Should().Be(q.GetProperty(field).GetString());
        }
    }

    [Fact]
    public async Task Review_requires_login()
    {
        (await factory.CreateClient().GetAsync("/api/review/queue")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Duplicate_email_is_conflict_and_wrong_password_is_401()
    {
        var c = factory.CreateClient();
        var body = new { email = "same@test.local", password = "secret123" };
        await c.PostAsJsonAsync("/api/auth/register", body);
        (await c.PostAsJsonAsync("/api/auth/register", body)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await c.PostAsJsonAsync("/api/auth/login", new { email = "same@test.local", password = "wrong" })).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await c.PostAsJsonAsync("/api/auth/login", body)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Study_flow_updates_cards_progress_and_daily_goal()
    {
        var c = await NewUserAsync();

        var added = await (await c.PostAsJsonAsync("/api/review/cards", new { lessonId = "1-1" })).Content.ReadFromJsonAsync<JsonElement>();
        var total = added.GetProperty("added").GetInt32();
        total.Should().BeGreaterThan(0);
        // thêm lại cả bài không tạo thẻ trùng
        (await (await c.PostAsJsonAsync("/api/review/cards", new { lessonId = "1-1" })).Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("added").GetInt32().Should().Be(0);

        var queue = await c.GetFromJsonAsync<JsonElement>("/api/review/queue");
        queue.GetProperty("dueCount").GetInt32().Should().Be(total);
        var wordId = queue.GetProperty("items")[0].GetProperty("word").GetProperty("id").GetInt32();

        var rated = await (await c.PostAsJsonAsync($"/api/review/{wordId}", new { rating = "Good" })).Content.ReadFromJsonAsync<JsonElement>();
        rated.GetProperty("dueCount").GetInt32().Should().Be(total - 1);
        rated.GetProperty("interval").GetDouble().Should().Be(1);

        var result = await (await c.PostAsJsonAsync("/api/practice/result", new { lessonId = "1-1", correct = 7, total = 10 })).Content.ReadFromJsonAsync<JsonElement>();
        result.GetProperty("score").GetInt32().Should().Be(70);
        for (var part = 0; part < 4; part++) (await c.PostAsync($"/api/lessons/1-1/parts/{part}", null)).EnsureSuccessStatusCode();

        var s = await c.GetFromJsonAsync<JsonElement>("/api/me/summary");
        s.GetProperty("today").GetInt32().Should().Be(11);   // 1 lượt ôn + 10 câu luyện
        s.GetProperty("streak").GetInt32().Should().Be(1);
        s.GetProperty("accuracy").GetInt32().Should().Be(70);
        s.GetProperty("lessonsDone").GetInt32().Should().Be(1);
        s.GetProperty("nextLesson").GetProperty("id").GetString().Should().Be("1-2");
    }

    [Fact]
    public async Task Invalid_input_is_400()
    {
        var c = await NewUserAsync();
        (await c.PostAsJsonAsync("/api/practice/result", new { correct = 5, total = 3 })).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await c.PostAsync("/api/lessons/1-1/parts/7", null)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await c.PostAsJsonAsync("/api/auth/register", new { email = "not-an-email", password = "secret123" })).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
