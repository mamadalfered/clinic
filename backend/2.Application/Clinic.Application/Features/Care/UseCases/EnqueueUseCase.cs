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

/// <summary>افزودن بیمار به صف یک پزشک برای امروز (حضوری یا آنلاین).</summary>
public sealed class EnqueueUseCase
{
    private readonly IQueueRepository _queue;
    private readonly IPatientRepository _patients;
    private readonly IDoctorRepository _doctors;
    private readonly IConsultEstimator _estimator;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly IQueueNotifier _notifier;

    public EnqueueUseCase(IQueueRepository queue, IPatientRepository patients, IDoctorRepository doctors,
        IConsultEstimator estimator, IUnitOfWork unitOfWork, ICurrentUser currentUser, IQueueNotifier notifier)
    {
        _queue = queue;
        _patients = patients;
        _doctors = doctors;
        _estimator = estimator;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _notifier = notifier;
    }

    public async Task<QueueTicketDto> ExecuteAsync(Guid doctorId, EnqueueRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = _currentUser.RequirePermission(PermissionKeys.CareWrite);
        var doctor = await _doctors.GetByIdAsync(doctorId, cancellationToken)
            ?? throw new NotFoundException("پزشک پیدا نشد.");
        if (!doctor.IsActive)
            throw new AppValidationException("این پزشک فعال نیست.");

        var patient = await QueueHelper.ResolvePatientAsync(_patients, request.PatientId,
            request.PatientFullName, request.PatientMobile, cancellationToken);

        var now = DateTime.UtcNow;
        var sameDay = await _queue.ListByDoctorDateAsync(doctorId, now.Date, now.Date.AddDays(1), cancellationToken);
        var number = QueueTicket.NextQueueNumber(sameDay.ToList());

        // اگر client مدت نداده، از مدل (Qwen/DeepSeek) تخمین بزن؛ null ⇒ بعداً fallback غیر-AI.
        var predicted = request.PredictedMinutes
            ?? await _estimator.EstimateMinutesAsync(request.Complaint, request.AgeGroup, request.IsFollowUp,
                cancellationToken);

        var ticket = QueueTicket.Create(doctorId, patient.Id, request.AppointmentId, now, number,
            request.Source, false, predicted, now);

        await _queue.AddAsync(ticket, cancellationToken);
        await _queue.AddEventAsync(QueueEvent.Create(ticket.Id, string.Empty, ticket.Status,
            "ورود به صف", userId, now), cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _notifier.QueueChangedAsync(doctorId, "enqueue", cancellationToken);

        return CareMapper.ToDto(ticket, patient.FullName);
    }
}
