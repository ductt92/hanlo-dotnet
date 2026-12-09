using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;

namespace HanLo.Api.Controllers;

/// <summary>
/// Phần chung của các API app React gọi qua @trang/sync: kiểm header X-App-Secret, trả lỗi dạng {"error"},
/// gắn X-Backend để client biết bản API nào đã trả lời (Node, Go hay .NET).
/// </summary>
public abstract class AppSecretController(IConfiguration cfg) : ControllerBase
{
    /// <summary>So mã X-App-Secret với Sync:AppSecret trong thời gian hằng; chưa cấu hình mã thì từ chối hết.</summary>
    protected bool Authorized()
    {
        var secret = cfg["Sync:AppSecret"];
        if (string.IsNullOrEmpty(secret)) return false;
        var got = Request.Headers["X-App-Secret"].ToString();
        return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(got), Encoding.UTF8.GetBytes(secret));
    }

    protected ObjectResult Send(int status, object body)
    {
        Response.Headers["X-Backend"] = "dotnet";
        Response.Headers.CacheControl = "no-store";
        return StatusCode(status, body);
    }

    protected ObjectResult Fail(int status, string error) => Send(status, new { error });
}
