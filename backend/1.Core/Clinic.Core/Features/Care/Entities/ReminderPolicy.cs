namespace Clinic.Core.Features.Care.Entities;

/// <summary>
/// سیاست یادآوری پیامکی. خالص و قابل‌تست: با توجه به «اکنون» و پنجره‌های ۲ و
/// ۲۴ ساعته و نوع یادآوری‌های قبلاً‌فرستاده‌شده، نوع یادآوری لازم را برمی‌گرداند.
/// </summary>
public static class ReminderPolicy
{
    public const double TwoHoursMinutes = 120;
    public const double TwentyFourHoursMinutes = 1440;

    /// <summary>نوع یادآوری لازم، یا null اگر نیازی نیست.</summary>
    public static string? NeedsReminder(ClinicAppointment appointment, DateTime nowUtc,
        IReadOnlyCollection<string> alreadySentKinds)
    {
        // فقط نوبت‌های قطعیِ آینده.
        if (appointment.Status is not (ClinicAppointmentStatuses.Booked or ClinicAppointmentStatuses.Confirmed))
            return null;

        var minutesToStart = (appointment.StartAtUtc - nowUtc).TotalMinutes;
        if (minutesToStart <= 0)
            return null;

        if (minutesToStart <= TwoHoursMinutes && !alreadySentKinds.Contains(SmsKinds.Reminder2))
            return SmsKinds.Reminder2;

        if (minutesToStart <= TwentyFourHoursMinutes && minutesToStart > TwoHoursMinutes
            && !alreadySentKinds.Contains(SmsKinds.Reminder24))
            return SmsKinds.Reminder24;

        return null;
    }
}
