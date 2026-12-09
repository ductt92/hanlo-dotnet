using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace HanLo.Api.Infrastructure;

public class NotFoundException(string message) : Exception(message);
public class BadRequestException(string message) : Exception(message);
public class ConflictException(string message) : Exception(message);

/// <summary>Đổi exception thành ProblemDetails với status code đúng nghĩa (IExceptionHandler của .NET 8).</summary>
public class ProblemExceptionHandler(IProblemDetailsService problems, ILogger<ProblemExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext ctx, Exception ex, CancellationToken ct)
    {
        var (status, title) = ex switch
        {
            BadRequestException => (400, "Dữ liệu không hợp lệ"),
            UnauthorizedAccessException => (401, "Chưa đăng nhập hoặc sai thông tin"),
            NotFoundException => (404, "Không tìm thấy"),
            ConflictException => (409, "Xung đột dữ liệu"),
            _ => (500, "Lỗi hệ thống")
        };
        if (status == 500) logger.LogError(ex, "Unhandled error on {Path}", ctx.Request.Path);
        ctx.Response.StatusCode = status;
        return await problems.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = ctx,
            Exception = ex,
            ProblemDetails = new ProblemDetails { Status = status, Title = title, Detail = status == 500 ? null : ex.Message }
        });
    }
}
