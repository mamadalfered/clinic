using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Common.Repositories;

/// <summary>مخزن اقلام موجودی.</summary>
public sealed class InventoryRepository : IInventoryRepository
{
    private readonly AppDbContext _context;

    public InventoryRepository(AppDbContext context) => _context = context;

    public async Task AddAsync(InventoryItem item, CancellationToken cancellationToken = default) =>
        await _context.InventoryItems.AddAsync(item, cancellationToken);

    public async Task<InventoryItem?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await _context.InventoryItems.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

    public async Task<IReadOnlyList<InventoryItem>> ListAsync(string? category, bool onlyActive, bool onlyLow,
        CancellationToken cancellationToken = default)
    {
        var query = _context.InventoryItems.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(category)) query = query.Where(item => item.Category == category);
        if (onlyActive) query = query.Where(item => item.IsActive);
        if (onlyLow) query = query.Where(item => item.Quantity <= item.ReorderLevel);

        return await query
            .OrderBy(item => item.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> NameExistsAsync(string name, Guid? exceptId, CancellationToken cancellationToken = default)
    {
        var normalized = name.Trim();
        return await _context.InventoryItems.AnyAsync(item =>
            item.Name == normalized && (exceptId == null || item.Id != exceptId), cancellationToken);
    }
}
