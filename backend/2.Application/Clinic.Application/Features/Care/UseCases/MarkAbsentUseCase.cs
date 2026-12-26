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

/// <summary>ثبت غیبت بیمار صدا زده‌شده (auto-defer تا دو بار، سپس noShow).</summary>
public sealed class MarkAbsentUseCase
{
    private readonly IQueueRepository _queue;
    private readonly IPatientRepository _patients;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly IQueueNotifier _notifier;

    public MarkAbsentUseCase(IQueueRepository queue, IPatientRepository patients, IUnitOfWork unitOfWork,
        ICurrentUser currentUser, IQueueNotifier notifier)
    {
        _queue = queue;
        _patients = patients;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _notifier = notifier;
    }

    public async Task<QueueTicketDto> ExecuteAsync(Guid ticketId, CancellationToken cancellationToken = default)
    {
        var userId = _currentUser.RequirePermission(PermissionKeys.CareWrite);
        var ticket = await _queue.GetByIdAsync(ticketId, cancellationToken)
            ?? throw new NotFoundException("تیکت صف پیدا نشد.");
        var from = ticket.Status;
        ticket.MarkAbsent(DateTime.UtcNow);
        await _queue.AddEventAsync(QueueEvent.Create(ticket.Id, from, ticket.Status, "غیبت", userId,
            DateTime.UtcNow), cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _notifier.QueueChangedAsync(ticket.DoctorId, "absent", cancellationToken);
        var patient = await _patients.GetByIdAsync(ticket.PatientId, cancellationToken);
        return CareMapper.ToDto(ticket, patient?.FullName ?? string.Empty);
    }
}
