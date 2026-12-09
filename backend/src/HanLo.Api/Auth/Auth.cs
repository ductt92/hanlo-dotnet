using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using HanLo.Core.Entities;
using Microsoft.IdentityModel.Tokens;

namespace HanLo.Api.Auth;

public class JwtOptions
{
    public string Issuer { get; set; } = "hanlo";
    public string Audience { get; set; } = "hanlo-web";
    public string Key { get; set; } = "";
    public int ExpiryDays { get; set; } = 30;
}

public class TokenService(Microsoft.Extensions.Options.IOptions<JwtOptions> options)
{
    private readonly JwtOptions _o = options.Value;

    public string Create(AppUser u)
    {
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, u.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, u.Email),
            new Claim("name", u.DisplayName),
        };
        var creds = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_o.Key)), SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(_o.Issuer, _o.Audience, claims, expires: DateTime.UtcNow.AddDays(_o.ExpiryDays), signingCredentials: creds);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

public static class ClaimsExtensions
{
    /// <summary>Id người dùng từ claim "sub"; null nếu chưa đăng nhập.</summary>
    public static int? UserId(this ClaimsPrincipal p) =>
        int.TryParse(p.FindFirstValue(JwtRegisteredClaimNames.Sub), out var id) ? id : null;

    public static int RequiredUserId(this ClaimsPrincipal p) =>
        p.UserId() ?? throw new UnauthorizedAccessException();
}
