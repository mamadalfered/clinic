namespace Clinic.Core.Common.Entities;

/// <summary>
/// رکورد حسابرسی (Audit Trail) — هر عملیات حساس یک ردیف این‌جا می‌نویسد.
///
/// <para>
/// قاعده: نوشتن حسابرسی نباید عملیات اصلی را بشکند. سرویس حسابرسی استثنا را
/// می‌بلعد و لاگ می‌کند (رجوع به <c>AuditLogService</c>) — چون اگر ثبت لاگ
/// شکست بخورد، نباید ویرایش کاربر از بین برود.
/// </para>
///
/// <para>
/// ⚠️ هیچ‌وقت رمز، توکن یا دادهٔ شخصی خام در <see cref="Details"/> ننویس.
/// </para>
/// </summary>
public class AuditLog
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>شناسهٔ کاربر انجام‌دهنده — برای عملیات سیستمی <c>null</c> است.</summary>
    public Guid? UserId { get; set; }

    /// <summary>کلید رویداد از کاتالوگ <c>AuditActions</c> (مثلاً <c>Items.Created</c>).</summary>
    public string Action { get; set; } = string.Empty;

    /// <summary>نوع موجودیت هدف (مثلاً <c>Item</c>).</summary>
    public string EntityType { get; set; } = string.Empty;

    /// <summary>شناسهٔ موجودیت هدف (رشته، تا برای هر نوع کلیدی کار کند).</summary>
    public string? EntityId { get; set; }

    /// <summary>توضیح خوانا برای اپراتور — بدون دادهٔ حساس.</summary>
    public string Details { get; set; } = string.Empty;

    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
