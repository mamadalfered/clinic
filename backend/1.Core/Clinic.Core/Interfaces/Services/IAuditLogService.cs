namespace Clinic.Core.Interfaces.Services;

/// <summary>
/// ثبت رویداد حسابرسی.
///
/// <para>
/// ⚠️ قرارداد مهم: پیاده‌سازی <b>نباید</b> استثنا را به فراخوان منتقل کند.
/// شکست ثبت لاگ نباید عملیات اصلی کاربر را شکست دهد. خطا فقط لاگ می‌شود.
/// </para>
/// </summary>
public interface IAuditLogService
{
    Task LogAsync(Guid? userId, string action, string entityType, string? entityId,
        string details, string? ipAddress = null, string? userAgent = null,
        CancellationToken cancellationToken = default);
}
