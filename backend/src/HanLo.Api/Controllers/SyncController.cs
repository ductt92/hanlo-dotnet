using System.Text;
using System.Text.Json;
using HanLo.Api.Data;
using HanLo.Core.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HanLo.Api.Controllers;

/// <summary>
/// Thay cho backend Node/Go của app React: cùng đường dẫn (/api/node/sync, /api/go/sync), cùng JSON vào/ra, cùng mã lỗi,
/// nên app React chạy nguyên, không sửa dòng nào. Lỗi trả dạng {"error": "..."} vì client đọc trường error.
/// </summary>
[ApiController]
[Route("api/{backend:regex(^(node|go|dotnet)$)}")]
public class SyncController(HanLoDbContext db, IConfiguration cfg) : AppSecretController(cfg)
{
    // Đúng ba khóa bản Node/Go nhận; không nhận khóa lạ để không ai ghi rác vào DB
    public static readonly HashSet<string> AllowedKeys = [
        "dadiqua-trip", // dấu tích địa điểm đã ghé trong chuyến đi
        "da-di-qua-v1", // trạng thái + ghi chú từng tỉnh
        "hanlo-v2",     // tiến độ học tiếng Trung
    ];
    private const int MaxBytes = 1 << 20;

    public record PutBody(JsonElement? Data, long? Base);

    [HttpGet("sync")]
    public async Task<IActionResult> Get([FromQuery] string? key)
    {
        if (Check(key) is { } err) return err;
        return Send(200, await LoadAsync(key!));
    }

    [HttpPut("sync")]
    public async Task<IActionResult> Put([FromQuery] string? key, [FromBody] PutBody? body)
    {
        if (Check(key) is { } err) return err;
        var baseVersion = body?.Base ?? 0;
        if (body?.Data is not { } data || data.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined || baseVersion < 0)
            return Fail(400, "dữ liệu không hợp lệ");
        var json = data.GetRawText();
        if (Encoding.UTF8.GetByteCount(json) > MaxBytes) return Fail(400, "dữ liệu quá lớn");

        var now = DateTime.UtcNow;
        bool ok;
        if (baseVersion == 0)
        {
            // Lần ghi đầu: chèn version 1; máy khác chèn trước thì khóa chính trùng → xung đột
            db.SyncDocs.Add(new SyncDoc { Key = key!, Data = json, Version = 1, UpdatedAt = now });
            try { await db.SaveChangesAsync(); ok = true; }
            catch (DbUpdateException) { db.ChangeTracker.Clear(); ok = false; }
        }
        else
        {
            // Một câu UPDATE có điều kiện version: không cần khóa dòng, hai máy ghi cùng lúc chỉ một máy thắng
            ok = await db.SyncDocs
                .Where(d => d.Key == key && d.Version == baseVersion)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(d => d.Data, json)
                    .SetProperty(d => d.Version, d => d.Version + 1)
                    .SetProperty(d => d.UpdatedAt, now)) == 1;
        }
        // 409: máy khác đã ghi trước, trả bản mới nhất để client gộp ba chiều rồi gửi lại
        return Send(ok ? 200 : 409, await LoadAsync(key!));
    }

    private async Task<object> LoadAsync(string key)
    {
        var d = await db.SyncDocs.AsNoTracking().FirstOrDefaultAsync(x => x.Key == key);
        return d is null
            ? new { key, data = (JsonElement?)null, version = 0L, updatedAt = (DateTime?)null }
            : new { key, data = (JsonElement?)JsonDocument.Parse(d.Data).RootElement, version = d.Version, updatedAt = (DateTime?)d.UpdatedAt };
    }

    private IActionResult? Check(string? key)
    {
        if (!Authorized()) return Fail(401, "sai mã đồng bộ");
        if (key is null || !AllowedKeys.Contains(key)) return Fail(400, "khóa không hợp lệ");
        return null;
    }
}
