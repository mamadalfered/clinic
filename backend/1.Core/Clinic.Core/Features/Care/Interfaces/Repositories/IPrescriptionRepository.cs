using Clinic.Core.Features.Care.Entities;

namespace Clinic.Core.Features.Care.Interfaces.Repositories;

public interface IPrescriptionRepository
{
    Task<Prescription?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Prescription>> ListByEncounterAsync(Guid encounterId, CancellationToken cancellationToken = default);
    Task AddAsync(Prescription prescription, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MedicationRecord>> ListMedicationsByPatientAsync(Guid patientId, int take,
        CancellationToken cancellationToken = default);
}
