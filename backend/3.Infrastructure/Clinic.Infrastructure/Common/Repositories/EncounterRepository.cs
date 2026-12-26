using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Common.Repositories;

/// <summary>ریپازیتوری ویزیت/مراجعه — بدون SaveChanges.</summary>
public sealed class EncounterRepository : IEncounterRepository
{
    private readonly AppDbContext _context;
    public EncounterRepository(AppDbContext context) => _context = context;

    public Task<Encounter?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _context.Encounters.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Encounter>> ListByPatientAsync(Guid patientId, CancellationToken cancellationToken = default) =>
        await _context.Encounters.AsNoTracking()
            .Where(e => e.PatientId == patientId)
            .OrderByDescending(e => e.CreatedAt)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(Encounter encounter, CancellationToken cancellationToken = default) =>
        await _context.Encounters.AddAsync(encounter, cancellationToken);
}
