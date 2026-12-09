using System.Net.Mail;
using HanLo.Api.Auth;
using HanLo.Api.Data;
using HanLo.Api.Infrastructure;
using HanLo.Api.Services;
using HanLo.Core.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HanLo.Api.Controllers;

public record RegisterRequest(string Email, string Password, string? DisplayName);
public record LoginRequest(string Email, string Password);
public record UserDto(int Id, string Email, string DisplayName, int DailyGoal, bool IntroDone);
public record AuthResponse(string Token, UserDto User);

[ApiController, Route("api/auth")]
public class AuthController(HanLoDbContext db, TokenService tokens, IClock clock) : ControllerBase
{
    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest r, CancellationToken ct)
    {
        var email = (r.Email ?? "").Trim().ToLowerInvariant();
        if (!MailAddress.TryCreate(email, out _)) throw new BadRequestException("Email không hợp lệ.");
        if ((r.Password ?? "").Length < 6) throw new BadRequestException("Mật khẩu tối thiểu 6 ký tự.");
        if (await db.Users.AnyAsync(u => u.Email == email, ct)) throw new ConflictException("Email này đã được đăng ký.");

        var user = new AppUser
        {
            Email = email,
            DisplayName = string.IsNullOrWhiteSpace(r.DisplayName) ? email.Split('@')[0] : r.DisplayName.Trim(),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(r.Password),
            CreatedAt = clock.UtcNow,
        };
        db.Users.Add(user);
        await db.SaveChangesAsync(ct);
        return Created("/api/me", new AuthResponse(tokens.Create(user), ToDto(user)));
    }

    [HttpPost("login")]
    public async Task<AuthResponse> Login(LoginRequest r, CancellationToken ct)
    {
        var email = (r.Email ?? "").Trim().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email, ct);
        // Cùng một thông báo cho sai email hay sai mật khẩu
        if (user is null || !BCrypt.Net.BCrypt.Verify(r.Password ?? "", user.PasswordHash))
            throw new UnauthorizedAccessException("Email hoặc mật khẩu không đúng.");
        return new AuthResponse(tokens.Create(user), ToDto(user));
    }

    internal static UserDto ToDto(AppUser u) => new(u.Id, u.Email, u.DisplayName, u.DailyGoal, u.IntroDone);
}
