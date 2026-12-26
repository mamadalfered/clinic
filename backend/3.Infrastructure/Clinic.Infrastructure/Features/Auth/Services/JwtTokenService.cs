using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Features.Auth.Entities;
using Clinic.Core.Interfaces.Services;
using Clinic.Infrastructure.Features.Auth.Options;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Clinic.Infrastructure.Features.Auth.Services;

/// <summary>
/// ساخت و هش توکن‌ها.
///
/// <para>
/// ⚠️ مجوزها (<c>perm</c>) داخل Access Token امضا می‌شوند. یعنی بررسی مجوز
/// در هر درخواست بدون رفتن به دیتابیس انجام می‌شود؛ هزینه‌اش این است که
/// تغییر دسترسی تا انقضای توکن (حداکثر ۱۵ دقیقه) اعمال نمی‌شود. این
/// معاوضهٔ آگاهانه است و در مستند امنیت ثبت شده.
/// </para>
/// </summary>
public sealed class JwtTokenService : ITokenService
{
    private readonly JwtOptions _options;
    private readonly TimeProvider _timeProvider;

    public JwtTokenService(IOptions<JwtOptions> options, TimeProvider timeProvider)
    {
        _options = options.Value;
        _timeProvider = timeProvider;
    }

    public TokenPair CreateTokens(User user, string? ipAddress) => Create(user);

    /// <summary>
    /// چرخش از نظر ساخت توکن تفاوتی با ساخت اولیه ندارد؛ تفاوت در باطل‌کردن
    /// توکن قبلی است که در UseCase انجام می‌شود. این متد جدا نگه داشته شده
    /// تا قصد در محل فراخوانی خوانا باشد.
    /// </summary>
    public TokenPair CreateTokensForRotation(User user, string? ipAddress) => Create(user);

    public string HashRefreshToken(string rawToken)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(rawToken));
        return Convert.ToBase64String(hash);
    }

    private TokenPair Create(User user)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var accessExpiresAt = now.AddMinutes(_options.AccessTokenExpiryMinutes);
        var refreshExpiresAt = now.AddDays(_options.RefreshTokenExpiryDays);

        var claims = new List<Claim>
        {
            new(AuthClaims.UserId, user.Id.ToString()),
            new(AuthClaims.FullName, user.FullName),
            new(AuthClaims.Email, user.Email),
            new(AuthClaims.Mobile, user.Mobile ?? string.Empty),
            new(AuthClaims.SecurityStamp, user.SecurityStamp),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
        };

        foreach (var role in user.RoleKeys)
            claims.Add(new Claim(AuthClaims.Role, role));

        foreach (var permission in RolePermissions.ForRoles(user.RoleKeys))
            claims.Add(new Claim(AuthClaims.Permission, permission));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.Key));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: now,
            expires: accessExpiresAt,
            signingCredentials: credentials);

        var accessToken = new JwtSecurityTokenHandler().WriteToken(token);

        /* Refresh Token: ۶۴ بایت تصادفی رمزنگارانه. ⚠️ Random.Shared یا
           Guid.NewGuid برای این کار کافی نیست؛ فقط CSPRNG قابل قبول است. */
        var refreshToken = Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(64));

        return new TokenPair(accessToken, accessExpiresAt, refreshToken, refreshExpiresAt);
    }
}
