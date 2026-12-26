namespace Clinic.Core.Features.Auth.Entities;

/// <summary>
/// Refresh Token — به‌صورت <b>هش</b> ذخیره می‌شود، نه متن خام.
///
/// <para>
/// ⚠️⚠️ چرا هش: اگر دیتابیس لو برود، توکن خام به مهاجم اجازهٔ ساخت نشست
/// می‌دهد. با هش SHA-256، مهاجم باید توکن ۲۵۶ بیتی را حدس بزند.
/// </para>
///
/// <para>
/// چرخش (Rotation): هر بار مصرف، توکن قبلی <see cref="RevokedAt"/> می‌گیرد و
/// توکن تازه صادر می‌شود. اگر توکن باطل‌شده دوباره استفاده شود، یعنی یا
/// توکن دزدیده شده یا کلاینت دوبار درخواست داده — در هر دو حالت همهٔ نشست‌های
/// کاربر باطل می‌شوند.
/// </para>
/// </summary>
public class RefreshToken
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }

    /// <summary>هش SHA-256 توکن (Base64). ایندکس یکتا روی این ستون است.</summary>
    public string TokenHash { get; set; } = string.Empty;

    public DateTime ExpiresAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? RevokedAt { get; set; }

    /// <summary>توکن جایگزین پس از چرخش (برای ردیابی زنجیره).</summary>
    public Guid? ReplacedByTokenId { get; set; }

    public string? CreatedByIp { get; set; }
    public string? RevokedByIp { get; set; }

    public bool IsActive => RevokedAt is null && ExpiresAt > DateTime.UtcNow;

    public User? User { get; set; }
}
