using Clinic.Core.Common;
using Clinic.Core.Exceptions;

namespace Clinic.Core.Features.Care.Entities;

/// <summary>نوع استثنای برنامهٔ حضور.</summary>
public static class ScheduleExceptionTypes
{
    /// <summary>مرخصی پزشک — اسلات‌های آن روز/بازه حذف می‌شوند.</summary>
    public const string Leave = "leave";
    /// <summary>تعطیلی — مانند مرخصی، کل روز حذف می‌شود.</summary>
    public const string Holiday = "holiday";
    /// <summary>شیفت اضافه — پنجرهٔ بازِ تازه‌ای برای آن روز ساخته می‌شود.</summary>
    public const string Extra = "extra";

    public static bool IsValid(string? type) => type is Leave or Holiday or Extra;
}

/// <summary>
/// استثنای یک‌روزهٔ برنامهٔ حضور. مرخصی/تعطیلی یک بازه (یا کل روز) را مسدود
/// می‌کند؛ «شیفت اضافه» یک پنجرهٔ تازه با اسلات‌های خودش می‌افزاید.
/// </summary>
public sealed class ScheduleException : BaseEntity
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid DoctorId { get; private set; }
    public DateTime Date { get; private set; }
    public string Type { get; private set; } = ScheduleExceptionTypes.Leave;
    public TimeOnly? StartTime { get; private set; }
    public TimeOnly? EndTime { get; private set; }
    public int SlotMinutes { get; private set; } = 15;
    public string? Reason { get; private set; }

    private ScheduleException() { } // EF

    public static ScheduleException Create(Guid doctorId, DateTime date, string? type,
        TimeOnly? startTime, TimeOnly? endTime, int? slotMinutes, string? reason, DateTime nowUtc)
    {
        if (doctorId == Guid.Empty)
            throw new AppValidationException("شناسهٔ پزشک نامعتبر است.");

        var normalizedType = (type ?? string.Empty).Trim().ToLowerInvariant();
        if (!ScheduleExceptionTypes.IsValid(normalizedType))
            throw new AppValidationException("نوع استثنا نامعتبر است (leave/holiday/extra).");

        var day = date.Kind == DateTimeKind.Utc ? date.Date : date.Date;

        if (normalizedType == ScheduleExceptionTypes.Extra)
        {
            if (startTime is null || endTime is null)
                throw new AppValidationException("برای شیفت اضافه، ساعت شروع و پایان الزامی است.");
            if (endTime <= startTime)
                throw new AppValidationException("ساعت پایان شیفت اضافه باید بعد از شروع باشد.");
            var slot = slotMinutes ?? 15;
            if (slot is < 5 or > 120)
                throw new AppValidationException("طول اسلات شیفت اضافه باید بین ۵ تا ۱۲۰ دقیقه باشد.");
            if ((endTime.Value.ToTimeSpan() - startTime.Value.ToTimeSpan()).TotalMinutes < slot)
                throw new AppValidationException("بازهٔ شیفت اضافه باید حداقل یک اسلات باشد.");
            return new ScheduleException
            {
                DoctorId = doctorId,
                Date = day,
                Type = normalizedType,
                StartTime = startTime,
                EndTime = endTime,
                SlotMinutes = slot,
                Reason = Trim(reason),
                CreatedAt = nowUtc,
            };
        }

        // leave / holiday: بازه اختیاری است؛ نبودش یعنی کل روز.
        if (startTime is not null && endTime is not null && endTime <= startTime)
            throw new AppValidationException("ساعت پایان استثنا باید بعد از شروع باشد.");

        return new ScheduleException
        {
            DoctorId = doctorId,
            Date = day,
            Type = normalizedType,
            StartTime = startTime,
            EndTime = endTime,
            SlotMinutes = slotMinutes ?? 15,
            Reason = Trim(reason),
            CreatedAt = nowUtc,
        };
    }

    /// <summary>آیا این استثنا یک اسلات محلی (TimeOnly) را در آن روز مسدود می‌کند؟</summary>
    public bool BlocksSlot(TimeOnly slotStart, TimeOnly slotEnd)
    {
        if (Type == ScheduleExceptionTypes.Extra)
            return false;
        // بازهٔ کامل روز اگر ساعتی ثبت نشده باشد.
        if (StartTime is null || EndTime is null)
            return true;
        return slotStart < EndTime.Value && slotEnd > StartTime.Value;
    }

    private static string? Trim(string? value)
    {
        var trimmed = (value ?? string.Empty).Trim();
        if (trimmed.Length == 0) return null;
        return trimmed.Length > 200 ? trimmed[..200] : trimmed;
    }
}
