using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Features.Care.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>
/// برد نمایشگر سالن (عمومی، بدون ورود): فقط شمارهٔ فعلی و شماره‌های در انتظار.
/// هیچ دادهٔ شخصی (نام/موبایل) برنمی‌گرداند.
/// </summary>
public sealed class GetQueueBoardUseCase
{
    private readonly IQueueRepository _queue;
    private readonly IDoctorRepository _doctors;

    public GetQueueBoardUseCase(IQueueRepository queue, IDoctorRepository doctors)
    {
        _queue = queue;
        _doctors = doctors;
    }

    public async Task<QueueBoardDto> ExecuteAsync(Guid doctorId, CancellationToken cancellationToken = default)
    {
        var doctor = await _doctors.GetByIdAsync(doctorId, cancellationToken)
            ?? throw new NotFoundException("پزشک پیدا نشد.");

        var now = DateTime.UtcNow;
        var tickets = await _queue.ListByDoctorDateAsync(doctorId, now.Date, now.Date.AddDays(1), cancellationToken);

        var current = tickets.FirstOrDefault(t => t.Status is QueueTicketStatuses.Called or QueueTicketStatuses.InConsult);
        var waiting = tickets.Where(t => t.Status == QueueTicketStatuses.Waiting)
            .OrderBy(t => t.QueueNumber).Select(t => t.QueueNumber).ToList();

        return new QueueBoardDto
        {
            DoctorId = doctorId,
            DoctorName = doctor.FullName,
            CurrentNumber = current?.QueueNumber,
            WaitingNumbers = waiting,
        };
    }
}
