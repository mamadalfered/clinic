using System.Globalization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Core.Features.Care.Services;
using Clinic.Core.Interfaces.Services;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>
/// دسترس‌پذیری عمومی یک پزشک (بدون نیاز به مجوز) — فقط پزشک فعال.
/// منطق مشترک با <see cref="GetDoctorAvailabilityUseCase"/> ولی بدون بررسی
/// <c>care.read</c> تا بیمار مهمان بتواند اسلات آزاد را ببیند.
/// </summary>
public sealed class GetPublicAvailabilityUseCase
{
    private readonly IDoctorRepository _doctors;
    private readonly IClinicAppointmentRepository _appointments;
    private readonly IClinicScheduling _scheduling;
    private readonly TimeProvider _clock;

    public GetPublicAvailabilityUseCase(IDoctorRepository doctors,
        IClinicAppointmentRepository appointments, IClinicScheduling scheduling, TimeProvider clock)
    {
        _doctors = doctors;
        _appointments = appointments;
        _scheduling = scheduling;
        _clock = clock;
    }

    public async Task<DoctorAvailabilityDto> ExecuteAsync(Guid doctorId, string? date,
        CancellationToken cancellationToken = default)
    {
        var doctor = await _doctors.GetByIdAsync(doctorId, cancellationToken)
            ?? throw new NotFoundException("پزشک پیدا نشد.");

        if (!DateTime.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var parsedDate))
            throw new AppValidationException("تاریخ باید به شکل YYYY-MM-DD باشد.");
        var localDate = DateOnly.FromDateTime(parsedDate);

        if (!doctor.IsActive)
            return new DoctorAvailabilityDto { DoctorId = doctorId, Date = date ?? string.Empty, IsPublished = false };

        var nowUtc = _clock.GetUtcNow();
        var schedules = await _doctors.ListSchedulesAsync(doctorId, cancellationToken);
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(_scheduling.TimeZoneId);

        var dayStartUtc = ToUtc(localDate.ToDateTime(new TimeOnly(0, 0)), timeZone);
        var dayEndUtc = ToUtc(localDate.ToDateTime(new TimeOnly(0, 0)).AddDays(1), timeZone);

        var dayAppointments = await _appointments.ListAsync(doctorId, dayStartUtc, dayEndUtc, cancellationToken);
        var busy = dayAppointments
            .Where(a => a.BlocksDoctorTime)
            .Select(a => new AvailableSlot(a.StartAtUtc, a.EndAtUtc))
            .ToList();

        var exceptions = await _doctors.ListExceptionsAsync(doctorId,
            localDate.ToDateTime(new TimeOnly(0, 0)), localDate.ToDateTime(new TimeOnly(0, 0)).AddDays(1),
            cancellationToken);

        var slots = AvailabilityCalculator.Compute(schedules, exceptions, localDate,
            _scheduling.TimeZoneId, busy, nowUtc, _scheduling.MinLeadMinutes, onlyPublished: true);

        return new DoctorAvailabilityDto
        {
            DoctorId = doctorId,
            Date = localDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            IsPublished = true,
            Slots = slots.Select(slot => new AvailableSlotDto
            {
                StartAtUtc = slot.StartUtc.ToString("O"),
                EndAtUtc = slot.EndUtc.ToString("O"),
                LocalStart = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(slot.StartUtc, DateTimeKind.Utc),
                    timeZone).ToString("HH:mm"),
            }).ToList(),
        };
    }

    private static DateTime ToUtc(DateTime unspecifiedLocal, TimeZoneInfo timeZone) =>
        TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(unspecifiedLocal, DateTimeKind.Unspecified), timeZone);
}
