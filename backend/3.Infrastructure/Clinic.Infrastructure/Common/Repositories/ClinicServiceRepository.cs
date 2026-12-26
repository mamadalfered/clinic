using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Common.Repositories;

/// <summary>ریپازیتوری خدمات کلینیک — بدون SaveChanges.</summary>
public sealed class ClinicServiceRepository : IClinicServiceRepository
{
    private readonly AppDbContext _context;

    public ClinicServiceRepository(AppDbContext context) => _context = context;

    public Task<ClinicService?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _context.ClinicServices.FirstOrDefaultAsync(service => service.Id == id, cancellationToken);

    public async Task<IReadOnlyList<ClinicService>> ListAsync(string? specialty, bool onlyActive,
        CancellationToken cancellationToken = default)
    {
        var query = _context.ClinicServices.AsNoTracking();

        if (onlyActive)
            query = query.Where(service => service.IsActive);

        if (!string.IsNullOrWhiteSpace(specialty))
            query = query.Where(service => service.Specialty == specialty);

        return await query.OrderBy(service => service.Name).ToListAsync(cancellationToken);
    }

    public async Task AddAsync(ClinicService service, CancellationToken cancellationToken = default) =>
        await _context.ClinicServices.AddAsync(service, cancellationToken);

    public Task<int> CountBySpecialtyAsync(string key, CancellationToken cancellationToken = default) =>
        _context.ClinicServices.CountAsync(s => s.Specialty == key, cancellationToken);
}
