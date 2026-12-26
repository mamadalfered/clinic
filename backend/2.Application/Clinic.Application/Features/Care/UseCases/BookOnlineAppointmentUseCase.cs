using System.Globalization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Core.Interfaces.Repositories;
using Clinic.Core.Interfaces.Services;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>
/// رزرو آنلاین بیمار (عمومی). زمان اسلات را با همان محاسبهٔ دسترس‌پذیری
/// تأیید می‌کند (سرور منبع حقیقت است؛ قیمت/بیعانه از دیتابیس خوانده می‌شود).
/// رزرو با بیعانه در وضعیت <c>pendingPayment</c> + مهلت hold ثبت می‌شود.
/// </summary>
public sealed class BookOnlineAppointmentUseCase
{
    private const int OnlineHoldMinutes = 15;

    private readonly GetPublicAvailabilityUseCase _availability;
    private readonly IDoctorRepository _doctors;
    private readonly IPatientRepository _patients;
    private readonly IClinicServiceRepository _services;
    private readonly IClinicAppointmentRepository _appointments;
    private readonly IClinicScheduling _scheduling;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _clock;
    private readonly IQueueNotifier _notifier;

    public BookOnlineAppointmentUseCase(GetPublicAvailabilityUseCase availability,
        IDoctorRepository doctors, IPatientRepository patients, IClinicServiceRepository services,
        IClinicAppointmentRepository appointments, IClinicScheduling scheduling,
        IUnitOfWork unitOfWork, TimeProvider clock, IQueueNotifier notifier)
    {
        _availability = availability;
        _doctors = doctors;
        _patients = patients;
        _services = services;
        _appointments = appointments;
        _scheduling = scheduling;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _notifier = notifier;
    }

    public async Task<BookAppointmentResult> ExecuteAsync(OnlineBookingRequest request,
        CancellationToken cancellationToken = default)
    {
        var doctor = await _doctors.GetByIdAsync(request.DoctorId, cancellationToken)
            ?? throw new NotFoundException("پزشک پیدا نشد.");

        if (!doctor.IsActive)
            throw new AppValidationException("این پزشک در حال حاضر نوبت نمی‌پذیرد.");

        if (!DateTime.TryParse(request.StartAtUtc, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var startUtc))
            throw new AppValidationException("زمان اسلات نامعتبر است.");

        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(_scheduling.TimeZoneId);
        var localDate = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(startUtc, DateTimeKind.Utc),
            timeZone);
        var dateKey = localDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        // تأیید اینکه اسلات درخواستی واقعاً آزاد و روی برنامهٔ حضور است.
        var availability = await _availability.ExecuteAsync(doctor.Id, dateKey, cancellationToken);
        var slot = availability.Slots.FirstOrDefault(s =>
            Math.Abs((ParseUtc(s.StartAtUtc) - startUtc).TotalMinutes) < 1)
            ?? throw new AppValidationException("این اسلات دیگر آزاد نیست. لطفاً ساعت دیگری انتخاب کنید.");

        var service = request.ServiceId is { } serviceId && serviceId != Guid.Empty
            ? await _services.GetByIdAsync(serviceId, cancellationToken)
            : null;

        var patient = await ResolvePatientAsync(request, cancellationToken);

        var now = _clock.GetUtcNow().UtcDateTime;
        var fee = service?.Price ?? doctor.VisitFee;
        var deposit = service?.DepositAmount ?? 0m;
        var durationMinutes = service?.DurationMinutes ?? 15;
        var endUtc = startUtc.AddMinutes(durationMinutes);

        var requiresPayment = deposit > 0;
        var status = requiresPayment ? ClinicAppointmentStatuses.PendingPayment : ClinicAppointmentStatuses.Booked;

        var appointment = ClinicAppointment.Create(doctor.Id, patient.Id, service?.Id, startUtc, endUtc,
            status, ClinicAppointmentSources.Online, fee, deposit,
            requiresPayment ? now.AddMinutes(OnlineHoldMinutes) : null, null, request.Note, now);

        await _appointments.AddAsync(appointment, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        // اطلاع زنده: بیمار دیگری ممکن است همین اسلات را ببیند → تازه شود.
        await _notifier.QueueChangedAsync(doctor.Id, "appointment", cancellationToken);

        return new BookAppointmentResult
        {
            Appointment = CareMapper.ToDto(appointment, doctor, patient, service),
            RequiresPayment = requiresPayment,
            DepositAmount = deposit,
            ExpiresAt = appointment.ExpiresAt,
        };
    }

    private async Task<Patient> ResolvePatientAsync(OnlineBookingRequest request,
        CancellationToken cancellationToken)
    {
        var mobile = Patient.NormalizeMobile(request.PatientMobile);

        var existing = await _patients.GetByMobileAsync(mobile, cancellationToken);
        if (existing is not null)
            return existing;

        var created = Patient.Create(request.PatientFullName, mobile, null, null, null, null,
            _clock.GetUtcNow().UtcDateTime);
        await _patients.AddAsync(created, cancellationToken);
        return created;
    }

    private static DateTime ParseUtc(string iso) =>
        DateTime.Parse(iso, CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);
}
