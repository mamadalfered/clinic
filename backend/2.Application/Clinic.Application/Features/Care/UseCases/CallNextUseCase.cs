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

/// <summary>صدای بیمار بعدی: اولین تیکت در انتظار و حاضر با کمترین شمارهٔ صف.</summary>
public sealed class CallNextUseCase
{
    private readonly IQueueRepository _queue;
    private readonly IPatientRepository _patients;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly IQueueNotifier _notifier;

    public CallNextUseCase(IQueueRepository queue, IPatientRepository patients, IUnitOfWork unitOfWork,
        ICurrentUser currentUser, IQueueNotifier notifier)
    {
        _queue = queue;
        _patients = patients;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _notifier = notifier;
    }

    public async Task<QueueTicketDto> ExecuteAsync(Guid doctorId, CancellationToken cancellationToken = default)
    {
        var userId = _currentUser.RequirePermission(PermissionKeys.CareWrite);
        var now = DateTime.UtcNow;
        var tickets = await _queue.ListByDoctorDateAsync(doctorId, now.Date, now.Date.AddDays(1), cancellationToken);

        if (tickets.Any(t => t.Status is QueueTicketStatuses.Called or QueueTicketStatuses.InConsult))
            throw new AppValidationException("یک بیمار در حال حاضر صدا زده یا در ویزیت است؛ ابتدا وضعیت او را مشخص کنید.");

        var candidate = tickets
            .Where(t => t.Status == QueueTicketStatuses.Waiting && t.IsArrived)
            .OrderBy(t => t.QueueNumber)
            .FirstOrDefault()
            ?? throw new AppValidationException("بیمار حاضری در انتظار نیست.");

        // فهرست با AsNoTracking است؛ برای ذخیره، همان تیکت را با tracking دوباره بار می‌خوانیم.
        var next = await _queue.GetByIdAsync(candidate.Id, cancellationToken)
            ?? throw new NotFoundException("تیکت صف پیدا نشد.");

        var from = next.Status;
        next.Call(now);
        await _queue.AddEventAsync(QueueEvent.Create(next.Id, from, next.Status, "صدا زده شد", userId, now),
            cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _notifier.QueueChangedAsync(doctorId, "call-next", cancellationToken);

        var patient = await _patients.GetByIdAsync(next.PatientId, cancellationToken);
        return CareMapper.ToDto(next, patient?.FullName ?? string.Empty);
    }
}
