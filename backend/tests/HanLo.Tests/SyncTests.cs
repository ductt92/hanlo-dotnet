using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;

namespace HanLo.Tests;

/// <summary>Hợp đồng /api/node/sync của app React (giống bản Node/Go): mã đồng bộ, khóa hợp lệ, khóa lạc quan theo version.</summary>
public class SyncTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    public const string Secret = "test-secret";
    private const string Url = "/api/node/sync?key=hanlo-v2";

    private HttpClient Client(string? secret = Secret)
    {
        var c = factory.CreateClient();
        if (secret is not null) c.DefaultRequestHeaders.Add("X-App-Secret", secret);
        return c;
    }

    private static async Task<JsonElement> Json(HttpResponseMessage r) => await r.Content.ReadFromJsonAsync<JsonElement>();

    [Fact]
    public async Task Wrong_or_missing_secret_is_401_with_error_field()
    {
        foreach (var c in new[] { Client(null), Client("sai") })
        {
            var r = await c.GetAsync(Url);
            r.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
            (await Json(r)).GetProperty("error").GetString().Should().Be("sai mã đồng bộ");
            r.Headers.GetValues("X-Backend").Should().Equal("dotnet");
        }
    }

    [Fact]
    public async Task Unknown_key_is_400()
    {
        var r = await Client().GetAsync("/api/node/sync?key=khac");
        r.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Write_read_and_conflict_follow_the_version()
    {
        var a = Client();
        var b = Client();

        // Còn trống: version 0, data null
        var empty = await Json(await a.GetAsync("/api/go/sync?key=hanlo-v2"));
        var start = empty.GetProperty("version").GetInt64();

        // Máy A ghi trên bản nó đang có
        var put = await a.PutAsJsonAsync(Url, new { data = new { cards = new { w1 = new { due = 1 } }, days = new[] { "2026-12-09" } }, @base = start });
        put.StatusCode.Should().Be(HttpStatusCode.OK);
        var v1 = (await Json(put)).GetProperty("version").GetInt64();
        v1.Should().Be(start + 1);

        // Máy B đọc được đúng JSON đó
        var got = await Json(await b.GetAsync(Url));
        got.GetProperty("version").GetInt64().Should().Be(v1);
        got.GetProperty("data").GetProperty("days")[0].GetString().Should().Be("2026-12-09");

        // B ghi trên bản cũ (start) → 409 kèm bản mới nhất, không ghi đè
        var stale = await b.PutAsJsonAsync(Url, new { data = new { cards = new { } }, @base = start });
        stale.StatusCode.Should().Be(HttpStatusCode.Conflict);
        var latest = await Json(stale);
        latest.GetProperty("version").GetInt64().Should().Be(v1);
        latest.GetProperty("data").GetProperty("cards").TryGetProperty("w1", out _).Should().BeTrue();

        // B gộp xong ghi lại trên v1 → thành công
        var retry = await b.PutAsJsonAsync(Url, new { data = new { cards = new { w1 = new { due = 1 }, w2 = new { due = 2 } } }, @base = v1 });
        retry.StatusCode.Should().Be(HttpStatusCode.OK);
        (await Json(retry)).GetProperty("version").GetInt64().Should().Be(v1 + 1);
    }

    [Fact]
    public async Task Missing_data_is_400()
    {
        var r = await Client().PutAsJsonAsync(Url, new { @base = 0 });
        r.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Json(r)).GetProperty("error").GetString().Should().Be("dữ liệu không hợp lệ");
    }

    [Fact]
    public async Task Ai_without_key_is_503()
    {
        var r = await Client().PostAsJsonAsync("/api/node/ai", new { contents = new[] { new { role = "user", parts = new[] { new { text = "你好" } } } } });
        r.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
    }
}
