using Clinic.Core.Features.Care.Entities;

namespace Clinic.Core.Features.Care.Interfaces.Repositories;

/// <summary>دسترسی به اقلام موجودی.</summary>
public interface IInventoryRepository
{
    Task AddAsync(InventoryItem item, CancellationToken cancellationToken = default);
    Task<InventoryItem?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<InventoryItem>> ListAsync(string? category, bool onlyActive, bool onlyLow,
        CancellationToken cancellationToken = default);
    Task<bool> NameExistsAsync(string name, Guid? exceptId, CancellationToken cancellationToken = default);
}
