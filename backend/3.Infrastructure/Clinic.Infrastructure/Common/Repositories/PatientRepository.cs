using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Common.Repositories;

/// <summary>ریپازیتوری بیمار — بدون SaveChanges (واحد کار).</summary>
public sealed class PatientRepository : IPatientRepository
{
    private readonly AppDbContext _context;

    public PatientRepository(AppDbContext context) => _context = context;

    public Task<Patient?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _context.Patients.FirstOrDefaultAsync(patient => patient.Id == id, cancellationToken);

    public Task<Patient?> GetByMobileAsync(string mobile, CancellationToken cancellationToken = default) =>
        _context.Patients.FirstOrDefaultAsync(patient => patient.Mobile == mobile, cancellationToken);

    public async Task<(IReadOnlyList<Patient> Items, int TotalCount)> ListAsync(string? search, int skip,
        int take, CancellationToken cancellationToken = default)
    {
        var query = _context.Patients.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(patient =>
                patient.FullName.Contains(term) || patient.Mobile.Contains(term) ||
                (patient.NationalCode != null && patient.NationalCode.Contains(term)));
        }

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(patient => patient.CreatedAt)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    public async Task AddAsync(Patient patient, CancellationToken cancellationToken = default) =>
        await _context.Patients.AddAsync(patient, cancellationToken);
}
