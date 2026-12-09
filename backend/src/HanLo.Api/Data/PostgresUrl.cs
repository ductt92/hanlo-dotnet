using Npgsql;

namespace HanLo.Api.Data;

/// <summary>Render / Neon / Heroku cấp chuỗi dạng URL (postgresql://user:pass@host:port/db), Npgsql chỉ nhận dạng key=value.</summary>
public static class PostgresUrl
{
    public static string ToConnectionString(string value)
    {
        if (!value.StartsWith("postgres://") && !value.StartsWith("postgresql://")) return value;
        var uri = new Uri(value);
        var user = uri.UserInfo.Split(':', 2);
        var csb = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : 5432,
            Database = uri.AbsolutePath.TrimStart('/'),
            Username = Uri.UnescapeDataString(user[0]),
            Password = user.Length > 1 ? Uri.UnescapeDataString(user[1]) : null,
        };
        // Máy chủ ngoài (có dấu chấm trong host) thì bắt buộc SSL; host nội bộ của Render (dpg-xxx) thì không cần
        csb.SslMode = uri.Host.Contains('.') ? SslMode.Require : SslMode.Prefer;
        return csb.ConnectionString;
    }
}
