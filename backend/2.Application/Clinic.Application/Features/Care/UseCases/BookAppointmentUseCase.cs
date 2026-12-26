using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Core.Interfaces.Repositories;
using Clinic.Core.Interfaces.Services;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>
/// ثبت نوبت توسط منشی (حضوری) یا بیمار (آنلاین).
///
/// <para>
/// ⚠️ رزرو آنلاین با وضعیت <c>pendingPayment</c> و مهلت ۱۵ دقیقه‌ای ثبت می‌شود؛
/// تا پرداخت بیعانه، زمان پزشک «هولد» است و پس از مهلت خودکار آزاد می‌شود.
/// نوبت حضوری منشی مستقیم <c>booked</c> است (پول در مطب گرفته می‌شود).
/// </para>
///
/// <para>
/// ⚠️ تداخل زمانی باید همین‌جا رد شود. بررسی فقط در فرانت یعنی دو منشی
/// هم‌زمان می‌توانند یک ساعت را بفروشند.
/// </para>
/// </summary>
public sealed class BookAppointmentUseCase
{
    private const int OnlineHoldMinutes = 15;

    private readonly IClinicAppointmentRepository _appointments;
    private readonly IDoctorRepository _doctors;
    private readonly IPatientRepository _patients;
    private readonly IClinicServiceRepository _services;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly IClinicScheduling _scheduling;
    private readonly IQueueNotifier _notifier;

    public BookAppointmentUseCase(IClinicAppointmentRepository appointments, IDoctorRepository doctors,
        IPatientRepository patients, IClinicServiceRepository services, IUnitOfWork unitOfWork,
        ICurrentUser currentUser, IClinicScheduling scheduling, IQueueNotifier notifier)
    {
        _appointments = appointments;
        _doctors = doctors;
        _patients = patients;
        _services = services;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _scheduling = scheduling;
        _notifier = notifier;
    }

    public async Task<BookAppointmentResult> ExecuteAsync(BookAppointmentRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = _currentUser.RequirePermission(PermissionKeys.CareWrite);

        var doctor = await _doctors.GetByIdAsync(request.DoctorId, cancellationToken)
            ?? throw new NotFoundException("پزشک پیدا نشد.");

        if (!doctor.IsActive)
            throw new AppValidationException("این پزشک در حال حاضر نوبت نمی‌پذیرد.");

        var patient = await ResolvePatientAsync(request, cancellationToken);

        ClinicService? service = null;
        if (request.ServiceId is { } serviceId && serviceId != Guid.Empty)
        {
            service = await _services.GetByIdAsync(serviceId, cancellationToken)
                ?? throw new NotFoundException("خدمت انتخاب‌شده پیدا نشد.");
        }

        var now = DateTime.UtcNow;
        var startAtUtc = NormalizeToUtc(request.StartAtUtc);

        if (startAtUtc <= now)
            throw new AppValidationException("زمان نوبت باید در آینده باشد.");

        var durationMinutes = service?.DurationMinutes ?? 15;
        var endAtUtc = startAtUtc.AddMinutes(durationMinutes);

        var capacity = await ResolveCapacityAsync(doctor.Id, startAtUtc, cancellationToken);
        var activeAtStart = await _appointments.CountActiveAtStartAsync(doctor.Id, startAtUtc, null,
            cancellationToken);
        if (activeAtStart >= capacity)
            throw new AppValidationException("ظرفیت این اسلات پر است؛ ساعت دیگری انتخاب کنید.");

        var isOnline = string.Equals(request.Source, ClinicAppointmentSources.Online,
            StringComparison.OrdinalIgnoreCase);

        var fee = service?.Price ?? doctor.VisitFee;
        var deposit = service?.DepositAmount ?? 0m;

        var appointment = ClinicAppointment.Create(doctor.Id, patient.Id, service?.Id, startAtUtc,
            endAtUtc,
            isOnline ? ClinicAppointmentStatuses.PendingPayment : ClinicAppointmentStatuses.Booked,
            isOnline ? ClinicAppointmentSources.Online : ClinicAppointmentSources.WalkIn,
            fee, deposit, isOnline ? now.AddMinutes(OnlineHoldMinutes) : null, userId,
            request.Note, now);

        await _appointments.AddAsync(appointment, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        // اطلاع زنده: دسترس‌پذیری این پزشک تغییر کرد (اسلات‌ها را تازه کن).
        await _notifier.QueueChangedAsync(doctor.Id, "appointment", cancellationToken);

        return new BookAppointmentResult
        {
            Appointment = CareMapper.ToDto(appointment, doctor, patient, service),
            RequiresPayment = isOnline && deposit > 0,
            DepositAmount = deposit,
            ExpiresAt = appointment.ExpiresAt,
        };
    }

    /// <summary>
    /// بیمار را پیدا یا می‌سازد: شناسه، یا موبایل (تکراری = همان بیمار)، یا
    /// بیمار تازه با نام و موبایل.
    /// </summary>
    private async Task<Patient> ResolvePatientAsync(BookAppointmentRequest request,
        CancellationToken cancellationToken)
    {
        if (request.PatientId is { } patientId && patientId != Guid.Empty)
        {
            return await _patients.GetByIdAsync(patientId, cancellationToken)
                ?? throw new NotFoundException("بیمار پیدا نشد.");
        }

        var mobile = Patient.NormalizeMobile(request.PatientMobile);

        var existing = await _patients.GetByMobileAsync(mobile, cancellationToken);
        if (existing is not null)
            return existing;

        var created = Patient.Create(request.PatientFullName, mobile, null, null, null, null,
            DateTime.UtcNow);

        await _patients.AddAsync(created, cancellationToken);

        return created;
    }

    private static DateTime NormalizeToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc),
    };

    /// <summary>ظرفیت اسلات از برنامهٔ حضور همان روز؛ نبودِ برنامه = ظرفیت ۱.</summary>
    private async Task<int> ResolveCapacityAsync(Guid doctorId, DateTime startUtc,
        CancellationToken cancellationToken)
    {
        var schedules = await _doctors.ListSchedulesAsync(doctorId, cancellationToken);
        if (schedules.Count == 0) return 1;

        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(_scheduling.TimeZoneId);
        var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(startUtc, DateTimeKind.Utc), timeZone);
        var weekday = CareWeekdays.FromDate(DateOnly.FromDateTime(local));
        var time = TimeOnly.FromDateTime(local);

        var match = schedules.FirstOrDefault(s => s.DayOfWeek == weekday
            && time >= s.StartTime && time < s.EndTime);

        return match?.CapacityPerSlot ?? 1;
    }
}
