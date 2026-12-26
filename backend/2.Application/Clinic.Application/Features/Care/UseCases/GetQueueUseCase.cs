using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Features.Care.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>وضعیت فعلی صف یک پزشک برای امروز (برای پنل پذیرش و polling).</summary>
public sealed class GetQueueUseCase
{
    private readonly IQueueRepository _queue;
    private readonly IPatientRepository _patients;
    private readonly ICurrentUser _currentUser;

    public GetQueueUseCase(IQueueRepository queue, IPatientRepository patients, ICurrentUser currentUser)
    {
        _queue = queue;
        _patients = patients;
        _currentUser = currentUser;
    }

    public async Task<QueueStateDto> ExecuteAsync(Guid doctorId, CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.CareRead);
        var now = DateTime.UtcNow;
        var tickets = await _queue.ListByDoctorDateAsync(doctorId, now.Date, now.Date.AddDays(1), cancellationToken);

        var names = new Dictionary<Guid, string>();
        foreach (var patientId in tickets.Select(t => t.PatientId).Distinct())
            names[patientId] = (await _patients.GetByIdAsync(patientId, cancellationToken))?.FullName ?? string.Empty;

        QueueTicketDto Map(QueueTicket t) => CareMapper.ToDto(t, names.TryGetValue(t.PatientId, out var n) ? n : string.Empty);

        var current = tickets.FirstOrDefault(t => t.Status is QueueTicketStatuses.Called or QueueTicketStatuses.InConsult);
        var waiting = tickets.Where(t => t.Status == QueueTicketStatuses.Waiting).OrderBy(t => t.QueueNumber).ToList();

        // میانگین متحرک مدت ویزیت از رکوردهای انجام‌شدهٔ همین پزشک (fallback پیش‌فرض).
        var avg = QueueEstimator.AverageConsultMinutes(
            tickets.Where(t => t.Status == QueueTicketStatuses.Done).Select(t => t.ActualMinutes));
        // ویزیت فعلی تقریباً یک واحدِ میانگین باقی مانده است.
        var currentRemaining = current is null ? 0 : avg;

        var waitingDtos = new List<QueueTicketDto>(waiting.Count);
        for (var i = 0; i < waiting.Count; i++)
        {
            var ahead = Enumerable.Repeat(avg, i); // i بیمار جلوتر
            var dto = Map(waiting[i]);
            dto.EstimatedWaitMinutes = QueueEstimator.EstimateWaitMinutes(currentRemaining, ahead);
            waitingDtos.Add(dto);
        }

        return new QueueStateDto
        {
            DoctorId = doctorId,
            ServiceDate = now.Date,
            Current = current is null ? null : Map(current),
            Waiting = waitingDtos,
            All = tickets.Select(Map).ToList(),
        };
    }
}
