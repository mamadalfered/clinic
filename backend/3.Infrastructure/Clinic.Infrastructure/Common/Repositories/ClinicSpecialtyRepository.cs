using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Common.Repositories;

/// <summary>مخزن کاتالوگ تخصص‌ها — بدون SaveChanges (به عهدهٔ IUnitOfWork).</summary>
public sealed class ClinicSpecialtyRepository : IClinicSpecialtyRepository
{
    private readonly AppDbContext _context;

    public ClinicSpecialtyRepository(AppDbContext context) => _context = context;

    public Task<Specialty?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _context.Specialties.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

    public Task<bool> ExistsByKeyAsync(string key, Guid? exceptId = null,
        CancellationToken cancellationToken = default) =>
        _context.Specialties.AnyAsync(s =>
            s.Key == key && (exceptId == null || s.Id != exceptId.Value), cancellationToken);

    public async Task<IReadOnlyList<Specialty>> ListAsync(bool onlyActive, CancellationToken cancellationToken = default)
    {
        var query = _context.Specialties.AsNoTracking();
        if (onlyActive)
            query = query.Where(s => s.IsActive);

        return await query
            .OrderBy(s => s.SortOrder)
            .ThenBy(s => s.Title)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Specialty specialty, CancellationToken cancellationToken = default) =>
        await _context.Specialties.AddAsync(specialty, cancellationToken);

    public Task RemoveAsync(Specialty specialty, CancellationToken cancellationToken = default)
    {
        _context.Specialties.Remove(specialty);
        return Task.CompletedTask;
    }
}
