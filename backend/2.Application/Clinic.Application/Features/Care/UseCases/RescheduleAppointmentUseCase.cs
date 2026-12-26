using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Core.Interfaces.Repositories;
using Clinic.Core.Interfaces.Services;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>
/// تغییر زمان نوبت فعال به اسلات جدید. اسلات مقصد باید آزاد باشد (تداخل با نوبت
///‌های دیگر پزشک ⇒ رد). نوبت خودش نادیده گرفته می‌شود.
/// </summary>
public sealed class RescheduleAppointmentUseCase
{
    private readonly IClinicAppointmentRepository _appointments;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly IQueueNotifier _notifier;

    public RescheduleAppointmentUseCase(IClinicAppointmentRepository appointments, IUnitOfWork unitOfWork,
        ICurrentUser currentUser, IQueueNotifier notifier)
    {
        _appointments = appointments;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _notifier = notifier;
    }

    public async Task ExecuteAsync(Guid id, RescheduleRequest request,
        CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.CareWrite);

        var appointment = await _appointments.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("نوبت پیدا نشد.");

        var start = request.StartAtUtc;
        if (start.Kind != DateTimeKind.Utc) start = DateTime.SpecifyKind(start, DateTimeKind.Utc);
        var duration = appointment.EndAtUtc - appointment.StartAtUtc;
        if (duration <= TimeSpan.Zero) duration = TimeSpan.FromMinutes(15);
        var end = start + duration;

        if (await _appointments.HasConflictAsync(appointment.DoctorId, start, end, appointment.Id, cancellationToken))
            throw new AppValidationException("اسلات مقصد برای این پزشک رزرو شده است.");

        appointment.Reschedule(start, end, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        // اطلاع زنده: اسلات قبلی آزاد و اسلات جدید پر شد.
        await _notifier.QueueChangedAsync(appointment.DoctorId, "appointment", cancellationToken);
    }
}
