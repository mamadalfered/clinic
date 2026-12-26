using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Core.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>ویرایش قلم موجودی (نام/دسته/واحد/حد سفارش/فعال/یادداشت).</summary>
public sealed class UpdateInventoryItemUseCase
{
    private readonly IInventoryRepository _inventory;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public UpdateInventoryItemUseCase(IInventoryRepository inventory, IUnitOfWork unitOfWork,
        ICurrentUser currentUser)
    {
        _inventory = inventory;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task<InventoryItemDto> ExecuteAsync(Guid id, InventoryItemRequest request,
        CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.InventoryWrite);

        var item = await _inventory.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("قلم موجودی پیدا نشد.");
        if (await _inventory.NameExistsAsync(request.Name, id, cancellationToken))
            throw new AppValidationException("قلمی با این نام قبلاً ثبت شده است.");

        item.Update(request.Name, request.Category, request.Unit, request.ReorderLevel,
            request.IsActive, request.Note, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return CareMapper.ToDto(item);
    }
}
