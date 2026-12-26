using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Core.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>ورود/خروج موجودی (انبار). خروج بیش از موجودی رد می‌شود.</summary>
public sealed class AdjustStockUseCase
{
    private readonly IInventoryRepository _inventory;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public AdjustStockUseCase(IInventoryRepository inventory, IUnitOfWork unitOfWork,
        ICurrentUser currentUser)
    {
        _inventory = inventory;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task<InventoryItemDto> ExecuteAsync(Guid id, AdjustStockRequest request,
        CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.InventoryWrite);

        var item = await _inventory.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("قلم موجودی پیدا نشد.");

        if (request.Direction == "in") item.StockIn(request.Amount, DateTime.UtcNow);
        else if (request.Direction == "out") item.StockOut(request.Amount, DateTime.UtcNow);
        else throw new AppValidationException("جهت موجودی نامعتبر است (in یا out).");

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return CareMapper.ToDto(item);
    }
}
