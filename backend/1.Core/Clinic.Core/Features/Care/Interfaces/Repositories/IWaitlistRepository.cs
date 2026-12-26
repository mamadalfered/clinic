using Clinic.Core.Features.Care.Entities;

namespace Clinic.Core.Features.Care.Interfaces.Repositories;

/// <summary>دسترسی به لیست انتظار.</summary>
public interface IWaitlistRepository
{
    Task AddAsync(WaitlistEntry entry, CancellationToken cancellationToken = default);
    Task<WaitlistEntry?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<WaitlistView>> ListAsync(Guid? doctorId, bool onlyActive,
        CancellationToken cancellationToken = default);
    Task<bool> ExistsActiveAsync(Guid patientId, Guid doctorId, DateTime preferredDateUtc,
        CancellationToken cancellationToken = default);
}
