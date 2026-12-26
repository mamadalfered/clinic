using Clinic.Core.Features.Care.Entities;

namespace Clinic.Core.Features.Care.Interfaces.Repositories;

public interface IQueueRepository
{
    Task<QueueTicket?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>تیکت‌های یک روز (پنجرهٔ UTC) برای یک پزشک، مرتب بر اساس شمارهٔ صف.</summary>
    Task<IReadOnlyList<QueueTicket>> ListByDoctorDateAsync(Guid doctorId, DateTime fromUtc,
        DateTime toUtc, CancellationToken cancellationToken = default);

    Task AddAsync(QueueTicket ticket, CancellationToken cancellationToken = default);
    Task AddEventAsync(QueueEvent ticketEvent, CancellationToken cancellationToken = default);
}
