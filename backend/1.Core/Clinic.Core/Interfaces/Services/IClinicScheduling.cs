namespace Clinic.Core.Interfaces.Services;

/// <summary>
/// پیکربندی زمان‌بندی کلینیک — منطقهٔ زمانی و حداقل فاصلهٔ رزرو.
///
/// <para>
/// برنامهٔ حضور پزشک به <b>ساعت محلی کلینیک</b> (TimeOnly) ذخیره می‌شود، ولی
/// نوبت‌ها UTC‌اند. تولید اسلات آزاد باید محلی را به UTC تبدیل کند؛ این کار
/// با منطقهٔ زمانی کلینیک انجام می‌شود، نه منطقهٔ زمانی سرور.
/// </para>
/// </summary>
public interface IClinicScheduling
{
    /// <summary>شناسهٔ IANA منطقهٔ زمانی کلینیک (پیش‌فرض: Asia/Tehran).</summary>
    string TimeZoneId { get; }

    /// <summary>حداقل فاصله (دقیقه) از «اکنون» تا ابتدای یک اسلات قابل‌رزرو.</summary>
    int MinLeadMinutes { get; }
}
