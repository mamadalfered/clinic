using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Common.Repositories;

/// <summary>ریپازیتوری نسخه (با اقلام دارو) — بدون SaveChanges.</summary>
public sealed class PrescriptionRepository : IPrescriptionRepository
{
    private readonly AppDbContext _context;
    public PrescriptionRepository(AppDbContext context) => _context = context;

    public Task<Prescription?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _context.Prescriptions.Include(p => p.Items).FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Prescription>> ListByEncounterAsync(Guid encounterId, CancellationToken cancellationToken = default) =>
        await _context.Prescriptions.AsNoTracking().Include(p => p.Items)
            .Where(p => p.EncounterId == encounterId)
            .OrderByDescending(p => p.IssuedAt)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(Prescription prescription, CancellationToken cancellationToken = default) =>
        await _context.Prescriptions.AddAsync(prescription, cancellationToken);

    public async Task<IReadOnlyList<MedicationRecord>> ListMedicationsByPatientAsync(Guid patientId, int take,
        CancellationToken cancellationToken = default)
    {
        var rows = await (
            from item in _context.PrescriptionItems.AsNoTracking()
            join rx in _context.Prescriptions.AsNoTracking() on item.PrescriptionId equals rx.Id
            join enc in _context.Encounters.AsNoTracking() on rx.EncounterId equals enc.Id
            where enc.PatientId == patientId
            orderby rx.IssuedAt descending
            select new MedicationRecord(enc.Id, item.DrugName, item.Dose, item.Frequency, item.DurationDays, rx.IssuedAt))
            .Take(take <= 0 ? 100 : take)
            .ToListAsync(cancellationToken);
        return rows;
    }
}
