using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Common.Repositories;

/// <summary>مخزن قوانین تداخل دارویی.</summary>
public sealed class DrugInteractionRepository : IDrugInteractionRepository
{
    private readonly AppDbContext _context;
    public DrugInteractionRepository(AppDbContext context) => _context = context;

    public async Task<IReadOnlyList<DrugInteractionRule>> ListActiveAsync(CancellationToken cancellationToken = default) =>
        await _context.DrugInteractionRules.AsNoTracking()
            .Where(rule => rule.IsActive)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(DrugInteractionRule rule, CancellationToken cancellationToken = default) =>
        await _context.DrugInteractionRules.AddAsync(rule, cancellationToken);
}
