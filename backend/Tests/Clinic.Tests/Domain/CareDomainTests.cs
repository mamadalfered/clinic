using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Entities;

namespace Clinic.Tests.Domain;

/// <summary>قواعد دامنهٔ کلینیک: موبایل بیمار، بازهٔ حضور و زمان نوبت.</summary>
public class CareDomainTests
{
    private static readonly DateTime Now = new(2026, 12, 13, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Patient_NormalizesMobileWithCountryPrefix()
    {
        var patient = Patient.Create("زهرا احمدی", "+989121234567", null, null, null, null, Now);

        Assert.Equal("09121234567", patient.Mobile);
    }

    [Fact]
    public void Patient_RejectsShortMobile() =>
        Assert.Throws<AppValidationException>(() =>
            Patient.Create("زهرا احمدی", "0912", null, null, null, null, Now));

    [Fact]
    public void Schedule_RejectsEndBeforeStart() =>
        Assert.Throws<AppValidationException>(() =>
            DoctorSchedule.Create(Guid.NewGuid(), 0, new TimeOnly(13, 0), new TimeOnly(9, 0), 15, Now));

    [Fact]
    public void Appointment_RejectsPastTime() =>
        Assert.Throws<AppValidationException>(() =>
            ClinicAppointment.Create(Guid.NewGuid(), Guid.NewGuid(), null, Now.AddHours(-1),
                Now.AddHours(-1).AddMinutes(15), ClinicAppointmentStatuses.Booked,
                ClinicAppointmentSources.WalkIn, 0, 0, null, null, null, Now));

    [Fact]
    public void Appointment_CancelFreesTheDoctorTime()
    {
        var appointment = ClinicAppointment.Create(Guid.NewGuid(), Guid.NewGuid(), null,
            Now.AddHours(2), Now.AddHours(2).AddMinutes(15), ClinicAppointmentStatuses.Booked,
            ClinicAppointmentSources.WalkIn, 0, 0, null, null, null, Now);

        Assert.True(appointment.BlocksDoctorTime);

        appointment.Cancel(Now);

        Assert.False(appointment.BlocksDoctorTime);
    }
}
