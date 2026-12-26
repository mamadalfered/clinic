using System.Globalization;
using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Core.Features.Care.Services;
using Clinic.Core.Interfaces.Services;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>
/// تولید اسلات‌های آزاد یک پزشک در یک تاریخ محلی — قلب موتور رزرو.
///
/// <para>
/// ⚠️ اسلات ذخیره نمی‌شود؛ در لحظه از برنامهٔ حضور ساخته و با نوبت‌های فعال
/// (تداخل)، گذشته و حداقل فاصلهٔ رزرو کم می‌شود. منبع حقیقت زمان، سرور است.
/// </para>
/// </summary>
public sealed class GetDoctorAvailabilityUseCase
{
    private readonly IDoctorRepository _doctors;
    private readonly IClinicAppointmentRepository _appointments;
    private readonly IClinicScheduling _scheduling;
    private readonly ICurrentUser _currentUser;
    private readonly TimeProvider _clock;

    public GetDoctorAvailabilityUseCase(IDoctorRepository doctors,
        IClinicAppointmentRepository appointments, IClinicScheduling scheduling,
        ICurrentUser currentUser, TimeProvider clock)
    {
        _doctors = doctors;
        _appointments = appointments;
        _scheduling = scheduling;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<DoctorAvailabilityDto> ExecuteAsync(Guid doctorId, string? date,
        CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.CareRead);

        var doctor = await _doctors.GetByIdAsync(doctorId, cancellationToken)
            ?? throw new NotFoundException("پزشک پیدا نشد.");

        if (!DateTime.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var parsedDate))
            throw new AppValidationException("تاریخ باید به شکل YYYY-MM-DD باشد.");
        var localDate = DateOnly.FromDateTime(parsedDate);

        var nowUtc = _clock.GetUtcNow();

        var schedules = await _doctors.ListSchedulesAsync(doctorId, cancellationToken);

        // پنجرهٔ UTC آن روز محلی برای واکشی نوبت‌های اشغال‌کننده.
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(_scheduling.TimeZoneId);
        var dayStartUtc = ToUtc(localDate.ToDateTime(new TimeOnly(0, 0)), timeZone);
        var dayEndUtc = ToUtc(localDate.ToDateTime(new TimeOnly(0, 0)).AddDays(1), timeZone);

        var dayAppointments = await _appointments.ListAsync(doctorId, dayStartUtc, dayEndUtc,
            cancellationToken);

        var exceptions = await _doctors.ListExceptionsAsync(doctorId,
            localDate.ToDateTime(new TimeOnly(0, 0)), localDate.ToDateTime(new TimeOnly(0, 0)).AddDays(1),
            cancellationToken);

        var busy = dayAppointments
            .Where(appointment => appointment.BlocksDoctorTime)
            .Select(appointment => new AvailableSlot(appointment.StartAtUtc, appointment.EndAtUtc))
            .ToList();

        var slots = AvailabilityCalculator.Compute(schedules, exceptions, localDate,
            _scheduling.TimeZoneId, busy, nowUtc, _scheduling.MinLeadMinutes, onlyPublished: false);

        return new DoctorAvailabilityDto
        {
            DoctorId = doctorId,
            Date = localDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            IsPublished = doctor.IsActive,
            Slots = slots.Select(slot => new AvailableSlotDto
            {
                StartAtUtc = slot.StartUtc.ToString("O"),
                EndAtUtc = slot.EndUtc.ToString("O"),
                LocalStart = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(slot.StartUtc,
                    DateTimeKind.Utc), timeZone).ToString("HH:mm"),
            }).ToList(),
        };
    }

    private static DateTime ToUtc(DateTime unspecifiedLocal, TimeZoneInfo timeZone) =>
        TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(unspecifiedLocal, DateTimeKind.Unspecified),
            timeZone);
}
