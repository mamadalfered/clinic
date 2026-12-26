using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Exceptions;

namespace Clinic.Tests.Domain;

/// <summary>دامنهٔ تغییر زمان نوبت (قفل رگرسیون).</summary>
public sealed class RescheduleDomainTests
{
    private static readonly DateTime Now = new(2026, 12, 15, 8, 0, 0, DateTimeKind.Utc);

    private static ClinicAppointment Booked() => ClinicAppointment.Create(
        Guid.NewGuid(), Guid.NewGuid(), null,
        Now.AddDays(2), Now.AddDays(2).AddMinutes(20),
        ClinicAppointmentStatuses.Booked, ClinicAppointmentSources.WalkIn,
        100000m, 0m, null, null, null, Now);

    [Fact]
    public void Reschedule_keeps_duration_and_updates_visit_date()
    {
        var appt = Booked();
        var newStart = Now.AddDays(5).AddHours(3);
        appt.Reschedule(newStart, newStart.AddMinutes(20), Now);

        Assert.Equal(newStart, appt.StartAtUtc);
        Assert.Equal(newStart.AddMinutes(20), appt.EndAtUtc);
        Assert.Equal(newStart.Date, appt.VisitDate);
    }

    [Fact]
    public void Reschedule_rejects_past_time()
    {
        var appt = Booked();
        Assert.Throws<AppValidationException>(() =>
            appt.Reschedule(Now.AddDays(-1), Now.AddDays(-1).AddMinutes(20), Now));
    }

    [Fact]
    public void Cancelled_appointment_cannot_be_rescheduled()
    {
        var appt = Booked();
        appt.Cancel(Now);
        Assert.Throws<DomainException>(() =>
            appt.Reschedule(Now.AddDays(6), Now.AddDays(6).AddMinutes(20), Now));
    }
}
