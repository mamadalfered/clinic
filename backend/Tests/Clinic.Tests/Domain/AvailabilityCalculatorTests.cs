using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Features.Care.Services;

namespace Clinic.Tests.Domain;

/// <summary>تولید اسلات آزاد — منطقهٔ زمانی UTC برای قطعیت.</summary>
public class AvailabilityCalculatorTests
{
    private static readonly DateOnly Sunday = new(2026, 12, 13); // یکشنبه → weekday 1
    private static readonly DateTimeOffset EarlyNow = new(2026, 12, 13, 0, 0, 0, TimeSpan.Zero);
    private static readonly Guid Doctor = Guid.NewGuid();

    private static DoctorSchedule Schedule(int day, string start, string end, int slot,
        int capacity = 1, bool published = true, DateOnly? validFrom = null, DateOnly? validTo = null) =>
        DoctorSchedule.Create(Doctor, day, TimeOnly.Parse(start), TimeOnly.Parse(end), slot,
            EarlyNow.UtcDateTime, capacity, published, validFrom, validTo);

    private static ScheduleException Exception(string type, string? start = null, string? end = null) =>
        ScheduleException.Create(Doctor, Sunday.ToDateTime(new TimeOnly(0, 0)), type,
            start is null ? null : TimeOnly.Parse(start), end is null ? null : TimeOnly.Parse(end),
            null, null, EarlyNow.UtcDateTime);

    private static List<AvailableSlot> Busy(params (string start, string end)[] ranges) =>
        ranges.Select(r => new AvailableSlot(Utc(r.start), Utc(r.end))).ToList();

    private static DateTime Utc(string hhmm)
    {
        var parts = hhmm.Split(':');
        return new DateTime(2026, 12, 13, int.Parse(parts[0]), int.Parse(parts[1]), 0, DateTimeKind.Utc);
    }

    private static IReadOnlyList<AvailableSlot> Compute(IReadOnlyList<DoctorSchedule> schedules,
        IReadOnlyList<AvailableSlot>? busy = null, IReadOnlyList<ScheduleException>? exceptions = null,
        bool onlyPublished = false, DateTimeOffset? now = null) =>
        AvailabilityCalculator.Compute(schedules, exceptions ?? Array.Empty<ScheduleException>(), Sunday,
            "UTC", busy ?? Array.Empty<AvailableSlot>(), now ?? EarlyNow, 0, onlyPublished);

    [Fact]
    public void GeneratesSlotsAcrossTheWindow()
    {
        var slots = Compute(new[] { Schedule(1, "09:00", "11:00", 30) });
        Assert.Equal(4, slots.Count);
        Assert.Equal(new DateTime(2026, 12, 13, 9, 0, 0, DateTimeKind.Utc), slots[0].StartUtc);
    }

    [Fact]
    public void SkipsPastSlotsBeforeMinLead()
    {
        var now = new DateTimeOffset(2026, 12, 13, 10, 0, 0, TimeSpan.Zero);
        var slots = Compute(new[] { Schedule(1, "09:00", "11:00", 30) }, now: now);
        Assert.Equal(new[] { "10:00", "10:30" }, slots.Select(s => s.StartUtc.ToString("HH:mm")));
    }

    [Fact]
    public void CapacityOne_RemovesBusySlot()
    {
        var slots = Compute(new[] { Schedule(1, "09:00", "11:00", 30) },
            Busy(("09:30", "10:00")));
        Assert.Equal(new[] { "09:00", "10:00", "10:30" }, slots.Select(s => s.StartUtc.ToString("HH:mm")));
    }

    [Fact]
    public void CapacityTwo_KeepsSlotUntilTwoBooked()
    {
        var schedule = Schedule(1, "09:00", "10:00", 30, capacity: 2);
        var oneBusy = Compute(new[] { schedule }, Busy(("09:00", "09:30")));
        Assert.Contains(oneBusy, s => s.StartUtc.ToString("HH:mm") == "09:00"); // 1 < 2

        var twoBusy = Compute(new[] { schedule },
            Busy(("09:00", "09:30"), ("09:00", "09:30")));
        Assert.DoesNotContain(twoBusy, s => s.StartUtc.ToString("HH:mm") == "09:00"); // 2 >= 2
    }

    [Fact]
    public void RespectsValidityWindow()
    {
        var schedule = Schedule(1, "09:00", "11:00", 30, validFrom: new DateOnly(2026, 12, 14));
        // تاریخ یکشنبه ۱۳ قبل از validFrom است → هیچ اسلاتی.
        Assert.Empty(Compute(new[] { schedule }));
    }

    [Fact]
    public void UnpublishedHiddenFromPublic()
    {
        var schedule = Schedule(1, "09:00", "11:00", 30, published: false);
        Assert.NotEmpty(Compute(new[] { schedule }, onlyPublished: false)); // پرسنل می‌بیند
        Assert.Empty(Compute(new[] { schedule }, onlyPublished: true));    // بیمار نه
    }

    [Fact]
    public void LeaveBlocksTheWholeDay()
    {
        var slots = Compute(new[] { Schedule(1, "09:00", "11:00", 30) },
            exceptions: new[] { Exception("leave") });
        Assert.Empty(slots);
    }

    [Fact]
    public void LeaveTimeRangeBlocksOnlyOverlappingSlots()
    {
        var slots = Compute(new[] { Schedule(1, "09:00", "11:00", 30) },
            exceptions: new[] { Exception("leave", "09:30", "10:00") });
        Assert.Equal(new[] { "09:00", "10:00", "10:30" }, slots.Select(s => s.StartUtc.ToString("HH:mm")));
    }

    [Fact]
    public void ExtraAddsSlotsOnNonWorkingDay()
    {
        // بدون برنامهٔ هفتگی، فقط شیفت اضافهٔ یک‌روزه اسلات می‌سازد (گام پیش‌فرض ۱۵ دقیقه).
        var slots = Compute(Array.Empty<DoctorSchedule>(),
            exceptions: new[] { Exception("extra", "18:00", "19:00") });
        Assert.Equal(new[] { "18:00", "18:15", "18:30", "18:45" }, slots.Select(s => s.StartUtc.ToString("HH:mm")));
    }
}
