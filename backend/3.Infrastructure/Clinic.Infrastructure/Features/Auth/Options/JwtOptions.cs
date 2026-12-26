namespace Clinic.Infrastructure.Features.Auth.Options;

/// <summary>
/// تنظیمات JWT — از بخش <c>Jwt</c> در appsettings/متغیرهای محیطی خوانده می‌شود.
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    /// <summary>
    /// کلید امضای متقارن (HMAC-SHA256). باید حداقل ۳۲ بایت باشد.
    /// ⚠️ هرگز در appsettings.json مقدار واقعی نگذار؛ از .env یا Secret Manager بیاور.
    /// </summary>
    public string Key { get; set; } = string.Empty;

    public string Issuer { get; set; } = "ClinicAPI";
    public string Audience { get; set; } = "ClinicApp";

    /// <summary>عمر Access Token — کوتاه، تا توکن دزدیده‌شده کم‌اثر باشد.</summary>
    public int AccessTokenExpiryMinutes { get; set; } = 15;

    /// <summary>
    /// عمر Refresh Token — بلندتر (۳۰ روز) تا در وب‌اپ موبایلی لاگین تکراری نباشد؛
    /// رفرش در اپ بی‌صدا انجام می‌شود و در هر مصرف چرخش (rotation) دارد.
    /// </summary>
    public int RefreshTokenExpiryDays { get; set; } = 30;
}
