using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Features.Care.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>فهرست اقلام موجودی (فیلتر دسته/فعال/فقط کمبود).</summary>
public sealed class ListInventoryUseCase
{
    private readonly IInventoryRepository _inventory;
    private readonly ICurrentUser _currentUser;

    public ListInventoryUseCase(IInventoryRepository inventory, ICurrentUser currentUser)
    {
        _inventory = inventory;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<InventoryItemDto>> ExecuteAsync(string? category, bool onlyActive,
        bool onlyLow, CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.InventoryRead);
        var items = await _inventory.ListAsync(category, onlyActive, onlyLow, cancellationToken);
        return items.Select(CareMapper.ToDto).ToList();
    }
}
