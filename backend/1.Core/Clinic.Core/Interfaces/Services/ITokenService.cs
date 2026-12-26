using Clinic.Core.Features.Auth.Entities;

namespace Clinic.Core.Interfaces.Services;

/// <summary>جفت توکن صادرشده پس از ورود/تمدید.</summary>
public sealed record TokenPair(
    string AccessToken,
    DateTime AccessTokenExpiresAt,
    string RefreshToken,
    DateTime RefreshTokenExpiresAt);

/// <summary>
/// سرویس توکن — ساخت JWT و مدیریت توکن تازه‌سازی.
/// پیاده‌سازی در Infrastructure است (System.IdentityModel / JwtSecurityTokenHandler).
/// </summary>
public interface ITokenService
{
    /// <summary>ساخت Access Token + Refresh Token خام (پیش از ذخیرهٔ هش).</summary>
    TokenPair CreateTokens(User user, string? ipAddress);

    /// <summary>هش SHA-256 توکن خام — همان چیزی که در دیتابیس ذخیره می‌شود.</summary>
    string HashRefreshToken(string rawToken);

    /// <summary>تهیهٔ توکن تازه با چرخش؛ توکن قدیمی باید پیش‌تر باطل شده باشد.</summary>
    TokenPair CreateTokensForRotation(User user, string? ipAddress);
}
