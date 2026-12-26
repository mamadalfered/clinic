using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Core.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>ایجاد قلم موجودی.</summary>
public sealed class CreateInventoryItemUseCase
{
    private readonly IInventoryRepository _inventory;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public CreateInventoryItemUseCase(IInventoryRepository inventory, IUnitOfWork unitOfWork,
        ICurrentUser currentUser)
    {
        _inventory = inventory;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task<InventoryItemDto> ExecuteAsync(InventoryItemRequest request,
        CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.InventoryWrite);

        if (await _inventory.NameExistsAsync(request.Name, null, cancellationToken))
            throw new AppValidationException("قلمی با این نام قبلاً ثبت شده است.");

        var item = InventoryItem.Create(request.Name, request.Category, request.Unit,
            request.Quantity, request.ReorderLevel, request.Note, DateTime.UtcNow);

        await _inventory.AddAsync(item, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return CareMapper.ToDto(item);
    }
}
