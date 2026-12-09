using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;

namespace HanLo.Api.Controllers;

/// <summary>
/// POST /api/node/ai cho màn Hỏi AI của app React: gọi Gemini bằng khóa giấu trên server (Ai:GeminiApiKey).
/// Chỉ chuyển tiếp đúng dạng hội thoại và cắt bớt độ dài, để không ai dùng API này làm proxy tùy ý.
/// Bản Node gốc thử lần lượt nhiều nhà cung cấp; bản này chỉ dùng Gemini.
/// </summary>
[ApiController]
[Route("api/{backend:regex(^(node|go|dotnet)$)}")]
public partial class AiController(IConfiguration cfg, IHttpClientFactory http, ILogger<AiController> log) : AppSecretController(cfg)
{
    private const int MaxTurns = 16, MaxChars = 8000;

    public record Part(string? Text);
    public record Content(string? Role, List<Part>? Parts);
    public record AiBody(string? Model, string? System, List<Content>? Contents);

    [GeneratedRegex(@"^gemini-[\w.-]{1,40}$")]
    private static partial Regex ModelRe();

    [HttpPost("ai")]
    public async Task<IActionResult> Ask([FromBody] AiBody? body, CancellationToken ct)
    {
        if (!Authorized()) return Fail(401, "sai mã đồng bộ");
        var key = cfg["Ai:GeminiApiKey"];
        if (string.IsNullOrEmpty(key)) return Fail(503, "máy chủ chưa có khóa AI (Ai:GeminiApiKey)");

        var contents = (body?.Contents ?? []).TakeLast(MaxTurns).Select(c => new
        {
            role = c.Role == "model" ? "model" : "user",
            parts = new[] { new { text = Cut(c.Parts?.FirstOrDefault()?.Text) } },
        }).ToList();
        if (contents.Count == 0) return Fail(400, "thiếu nội dung hội thoại");
        var system = Cut(body?.System).Trim();
        var model = body?.Model is { } m && ModelRe().IsMatch(m) ? m : cfg["Ai:GeminiModel"] ?? "gemini-2.5-flash";

        using var req = new HttpRequestMessage(HttpMethod.Post,
            $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(model)}:generateContent")
        {
            Content = JsonContent.Create(system.Length > 0
                ? new { systemInstruction = new { parts = new[] { new { text = system } } }, contents }
                : (object)new { contents }),
        };
        req.Headers.Add("x-goog-api-key", key);

        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromSeconds(30));
            using var res = await http.CreateClient().SendAsync(req, cts.Token);
            using var doc = await JsonDocument.ParseAsync(await res.Content.ReadAsStreamAsync(cts.Token), cancellationToken: cts.Token);
            if (!res.IsSuccessStatusCode)
            {
                var msg = doc.RootElement.TryGetProperty("error", out var e) && e.TryGetProperty("message", out var mm) ? mm.GetString() : null;
                return Fail(res.StatusCode == System.Net.HttpStatusCode.TooManyRequests ? 429 : 502, $"Gemini: {msg ?? $"lỗi {(int)res.StatusCode}"}");
            }
            var text = string.Concat(doc.RootElement.GetProperty("candidates")[0].GetProperty("content").GetProperty("parts")
                .EnumerateArray().Select(p => p.TryGetProperty("text", out var t) ? t.GetString() : ""));
            return Send(200, new { text, provider = "gemini", model });
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or KeyNotFoundException or IndexOutOfRangeException)
        {
            log.LogWarning(ex, "Gọi Gemini lỗi");
            return Fail(502, "không gọi được Gemini");
        }
    }

    private static string Cut(string? s) => s is null ? "" : s.Length <= MaxChars ? s : s[..MaxChars];
}
