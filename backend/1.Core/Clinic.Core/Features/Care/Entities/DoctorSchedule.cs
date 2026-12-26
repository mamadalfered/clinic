using Clinic.Core.Common;
using Clinic.Core.Exceptions;

namespace Clinic.Core.Features.Care.Entities;

/// <summary>
/// روزهای هفته با شمارهٔ ایرانی: ۰ = شنبه … ۶ = جمعه.
///
/// <para>
/// ⚠️ عمداً از <c>DayOfWeek</c> دات‌نت استفاده نمی‌شود: آن یکشنبه را ۰ می‌گیرد
/// و هر اشتباه تبدیل، نوبت را یک روز جابه‌جا می‌کند. شمارهٔ ایرانی صریح است.
/// </para>
/// </summary>
public static class CareWeekdays
{
    public static readonly IReadOnlyDictionary<int, string> Names = new Dictionary<int, string>
    {
        [0] = "شنبه",
        [1] = "یکشنبه",
        [2] = "دوشنبه",
        [3] = "سه‌شنبه",
        [4] = "چهارشنبه",
        [5] = "پنجشنبه",
        [6] = "جمعه",
    };

    public static bool IsValid(int day) => day is >= 0 and <= 6;

    /// <summary>تبدیل تاریخ میلادی به شمارهٔ روز ایرانی (۰ = شنبه).</summary>
    public static int FromDate(DateOnly date)
    {
        // DayOfWeek: Sunday = 0 … Saturday = 6 → ایرانی: Saturday = 0 … Friday = 6
        var offset = ((int)date.DayOfWeek + 1) % 7;
        return offset;
    }
}

/// <summary>
/// یک بازهٔ حضور هفتگی پزشک در کلینیک — «شنبه‌ها ۹ تا ۱۳، هر ۱۵ دقیقه».
///
/// <para>
/// ⚠️ نوبت آزاد از همین ردیف‌ها ساخته می‌شود؛ نبودِ ردیف برای یک روز یعنی
/// «پزشک آن روز نیست»، نه «همه‌روزه آزاد».
/// </para>
/// </summary>
public sealed class DoctorSchedule : BaseEntity
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid DoctorId { get; private set; }
    public int DayOfWeek { get; private set; }
    public TimeOnly StartTime { get; private set; }
    public TimeOnly EndTime { get; private set; }
    public int SlotMinutes { get; private set; } = 15;

    /// <summary>چند بیمار هم‌زمان می‌توانند روی یک اسلات (شروع یکسان) رزرو شوند.</summary>
    public int CapacityPerSlot { get; private set; } = 1;

    /// <summary>آیا این شیفت به بیمار نشان داده شود (وگرنه فقط داخلی/پرسنل).</summary>
    public bool IsPublished { get; private set; } = true;

    /// <summary>پنجرهٔ اعتبار الگوی هفتگی؛ تغییر شیفت، گذشته را خراب نکند.</summary>
    public DateOnly? ValidFrom { get; private set; }
    public DateOnly? ValidTo { get; private set; }

    private DoctorSchedule() { } // EF

    public static DoctorSchedule Create(Guid doctorId, int dayOfWeek, TimeOnly startTime,
        TimeOnly endTime, int slotMinutes, DateTime nowUtc, int capacityPerSlot = 1,
        bool isPublished = true, DateOnly? validFrom = null, DateOnly? validTo = null)
    {
        if (doctorId == Guid.Empty)
            throw new AppValidationException("شناسهٔ پزشک نامعتبر است.");

        if (!CareWeekdays.IsValid(dayOfWeek))
            throw new AppValidationException("روز هفته نامعتبر است.");

        if (endTime <= startTime)
            throw new AppValidationException("ساعت پایان باید بعد از ساعت شروع باشد.");

        if (slotMinutes is < 5 or > 120)
            throw new AppValidationException("طول هر نوبت باید بین ۵ تا ۱۲۰ دقیقه باشد.");

        if ((endTime.ToTimeSpan() - startTime.ToTimeSpan()).TotalMinutes < slotMinutes)
            throw new AppValidationException("بازهٔ حضور باید حداقل به اندازهٔ یک نوبت باشد.");

        if (capacityPerSlot is < 1 or > 20)
            throw new AppValidationException("ظرفیت هر اسلات باید بین ۱ تا ۲۰ باشد.");

        if (validFrom is { } from && validTo is { } to && to < from)
            throw new AppValidationException("پایان بازهٔ اعتبار نمی‌تواند قبل از شروع آن باشد.");

        return new DoctorSchedule
        {
            DoctorId = doctorId,
            DayOfWeek = dayOfWeek,
            StartTime = startTime,
            EndTime = endTime,
            SlotMinutes = slotMinutes,
            CapacityPerSlot = capacityPerSlot,
            IsPublished = isPublished,
            ValidFrom = validFrom,
            ValidTo = validTo,
            CreatedAt = nowUtc,
        };
    }
}
