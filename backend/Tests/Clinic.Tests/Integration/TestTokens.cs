using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;

namespace Clinic.Tests.Integration;

/// <summary>
/// ساخت توکن JWT واقعی برای نقش‌ها — همان Claimهایی که توکن تولیدی برنامه دارد.
/// </summary>
public static class TestTokens
{
    public static string Create(string role, Guid? userId = null, string? mobile = null)
    {
        var id = userId ?? Guid.NewGuid();

        var claims = new List<Claim>
        {
            new(AuthClaims.UserId, id.ToString()),
            new(AuthClaims.Role, role),
            new(AuthClaims.FullName, "کاربر تست " + role),
            new(AuthClaims.Email, $"{role}-{id:N}@tests.local"),
        };

        if (!string.IsNullOrWhiteSpace(mobile))
            claims.Add(new Claim(AuthClaims.Mobile, mobile));

        claims.AddRange(RolePermissions.ForRole(role)
            .Select(permission => new Claim(AuthClaims.Permission, permission)));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(TestConfig.JwtKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: TestConfig.Issuer,
            audience: TestConfig.Audience,
            claims: claims,
            notBefore: DateTime.UtcNow.AddMinutes(-1),
            expires: DateTime.UtcNow.AddHours(1),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}