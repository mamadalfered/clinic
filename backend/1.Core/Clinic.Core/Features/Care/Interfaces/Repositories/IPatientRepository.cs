using Clinic.Core.Features.Care.Entities;

namespace Clinic.Core.Features.Care.Interfaces.Repositories;

public interface IPatientRepository
{
    Task<Patient?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Patient?> GetByMobileAsync(string mobile, CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<Patient> Items, int TotalCount)> ListAsync(string? search, int skip, int take,
        CancellationToken cancellationToken = default);

    Task AddAsync(Patient patient, CancellationToken cancellationToken = default);
}
