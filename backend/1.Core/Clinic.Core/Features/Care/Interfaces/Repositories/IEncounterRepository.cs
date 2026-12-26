using Clinic.Core.Features.Care.Entities;

namespace Clinic.Core.Features.Care.Interfaces.Repositories;

public interface IEncounterRepository
{
    Task<Encounter?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Encounter>> ListByPatientAsync(Guid patientId, CancellationToken cancellationToken = default);
    Task AddAsync(Encounter encounter, CancellationToken cancellationToken = default);
}
