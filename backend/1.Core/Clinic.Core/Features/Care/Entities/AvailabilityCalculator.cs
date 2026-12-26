using Clinic.Core.Features.Care.Entities;

namespace Clinic.Core.Features.Care.Services;

/// <summary>یک اسلات آزاد (UTC) که از برنامهٔ حضور ساخته شده است.</summary>
public readonly record struct AvailableSlot(DateTime StartUtc, DateTime EndUtc);

/// <summary>
/// تولید اسلات آزاد از برنامهٔ حضور هفتگی + استثناهای یک‌روزه.
///
/// <para>
/// منطق خالص و بدون وابستگی به مخزن/EF تا مستقیم قابل‌تست باشد. ورودی‌ها:
/// بازه‌های حضور همان روز، استثناهای آن تاریخ، تاریخ محلی، منطقهٔ زمانی،
/// بازه‌های اشغال‌شده (UTC)، «اکنون»، حداقل فاصلهٔ رزرو، و اینکه فقط شیفت‌های
/// منتشرشده شمرده شوند.
/// </para>
/// </summary>
public static class AvailabilityCalculator
{
    public static IReadOnlyList<AvailableSlot> Compute(
        IReadOnlyList<DoctorSchedule> schedules,
        IReadOnlyList<ScheduleException> exceptions,
        DateOnly localDate,
        string timeZoneId,
        IReadOnlyList<AvailableSlot> busyUtc,
        DateTimeOffset nowUtc,
        int minLeadMinutes,
        bool onlyPublished)
    {
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        var weekday = CareWeekdays.FromDate(localDate);
        var minStartUtc = nowUtc.UtcDateTime.AddMinutes(Math.Max(0, minLeadMinutes));

        var dayExceptions = exceptions
            .Where(e => e.Date.Date == localDate.ToDateTime(new TimeOnly(0, 0)).Date)
            .ToList();
        var blockers = dayExceptions
            .Where(e => e.Type != ScheduleExceptionTypes.Extra)
            .ToList();

        var slots = new List<AvailableSlot>();

        foreach (var schedule in schedules.Where(s => s.DayOfWeek == weekday))
        {
            if (!IsValidOn(schedule, localDate)) continue;
            if (onlyPublished && !schedule.IsPublished) continue;

            AddSlots(slots, schedule.StartTime, schedule.EndTime, schedule.SlotMinutes,
                schedule.CapacityPerSlot, localDate, timeZone, minStartUtc, blockers, busyUtc);
        }

        // شیفت‌های اضافه: پنجرهٔ تازه با ظرفیت ۱.
        foreach (var extra in dayExceptions.Where(e => e.Type == ScheduleExceptionTypes.Extra
                     && e.StartTime is not null && e.EndTime is not null))
        {
            AddSlots(slots, extra.StartTime!.Value, extra.EndTime!.Value, extra.SlotMinutes,
                1, localDate, timeZone, minStartUtc, blockers, busyUtc);
        }

        return DedupeAndSort(slots);
    }

    private static void AddSlots(List<AvailableSlot> output, TimeOnly start, TimeOnly end,
        int slotMinutes, int capacity, DateOnly localDate, TimeZoneInfo timeZone,
        DateTime minStartUtc, IReadOnlyList<ScheduleException> blockers,
        IReadOnlyList<AvailableSlot> busy)
    {
        var cursor = start;
        while (cursor.AddMinutes(slotMinutes) <= end)
        {
            var startUtc = TimeZoneInfo.ConvertTimeToUtc(
                DateTime.SpecifyKind(localDate.ToDateTime(cursor), DateTimeKind.Unspecified), timeZone);
            var endUtc = startUtc.AddMinutes(slotMinutes);

            if (startUtc >= minStartUtc
                && !IsBlocked(cursor, cursor.AddMinutes(slotMinutes), blockers)
                && OverlapCount(startUtc, endUtc, busy) < capacity)
            {
                output.Add(new AvailableSlot(startUtc, endUtc));
            }

            cursor = cursor.AddMinutes(slotMinutes);
        }
    }

    private static bool IsValidOn(DoctorSchedule schedule, DateOnly date)
    {
        if (schedule.ValidFrom is { } from && date < from) return false;
        if (schedule.ValidTo is { } to && date > to) return false;
        return true;
    }

    private static bool IsBlocked(TimeOnly slotStart, TimeOnly slotEnd,
        IReadOnlyList<ScheduleException> blockers) =>
        blockers.Any(blocker => blocker.BlocksSlot(slotStart, slotEnd));

    private static int OverlapCount(DateTime startUtc, DateTime endUtc, IReadOnlyList<AvailableSlot> busy)
    {
        var count = 0;
        foreach (var item in busy)
            if (item.StartUtc < endUtc && item.EndUtc > startUtc)
                count++;
        return count;
    }

    private static IReadOnlyList<AvailableSlot> DedupeAndSort(List<AvailableSlot> slots)
    {
        slots.Sort((a, b) => a.StartUtc.CompareTo(b.StartUtc));
        var seen = new HashSet<DateTime>();
        var result = new List<AvailableSlot>(slots.Count);
        foreach (var slot in slots)
            if (seen.Add(slot.StartUtc))
                result.Add(slot);
        return result;
    }
}
