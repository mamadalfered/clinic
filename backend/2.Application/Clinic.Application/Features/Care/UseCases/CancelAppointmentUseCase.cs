using Clinic.Application.Common.Authorization;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Core.Interfaces.Repositories;
using Clinic.Core.Interfaces.Services;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>لغو نوبت — آزادکردن زمان پزشک و ثبت دلیل در یادداشت.</summary>
public sealed class CancelAppointmentUseCase
{
    private readonly IClinicAppointmentRepository _appointments;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly IQueueNotifier _notifier;

    public CancelAppointmentUseCase(IClinicAppointmentRepository appointments,
        IUnitOfWork unitOfWork, ICurrentUser currentUser, IQueueNotifier notifier)
    {
        _appointments = appointments;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _notifier = notifier;
    }

    public async Task ExecuteAsync(Guid id, string? reason,
        CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.CareWrite);

        var appointment = await _appointments.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("نوبت پیدا نشد.");

        appointment.Cancel(DateTime.UtcNow);

        if (!string.IsNullOrWhiteSpace(reason))
        {
            var note = reason.Trim();
            /* یادداشت کوتاه نگه داشته می‌شود تا با ستون ۱۰۰۰ کاراکتری هم‌خوان بماند. */
            appointment.RecordNote(note.Length <= 1000 ? note : note[..1000]);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        // اطلاع زنده: اسلات آزاد شد.
        await _notifier.QueueChangedAsync(appointment.DoctorId, "appointment", cancellationToken);
    }
}
