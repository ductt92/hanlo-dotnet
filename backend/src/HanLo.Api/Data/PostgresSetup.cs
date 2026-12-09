using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;

namespace HanLo.Api.Data;

/// <summary>
/// PostgreSQL có thể là cơ sở dữ liệu đang dùng chung với bản Node/Go (Neon), đã có sẵn bảng docs, term, catalog_*…
/// EnsureCreated sẽ bỏ qua vì DB "đã có bảng", nên tự làm: tạo docs y như backend/node/common.js, rồi tạo các bảng
/// trong schema hanlo nếu chưa có. Không đụng tới bảng nào khác của bản Node/Go.
/// </summary>
public static class PostgresSetup
{
    public static async Task EnsureCreatedAsync(HanLoDbContext db)
    {
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS public.docs (
              key        text PRIMARY KEY,
              data       jsonb NOT NULL,
              version    bigint NOT NULL,
              updated_at timestamptz NOT NULL DEFAULT now()
            )
            """);

        var exists = await db.Database.SqlQueryRaw<bool>(
            """SELECT to_regclass('hanlo."Levels"') IS NOT NULL AS "Value" """).SingleAsync();
        if (!exists) await db.GetService<IRelationalDatabaseCreator>().CreateTablesAsync();
    }
}
