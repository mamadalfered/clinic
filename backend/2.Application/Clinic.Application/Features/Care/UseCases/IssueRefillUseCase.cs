using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Core.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>صدور یک بار تکرار نسخه (refill) برای یک قلم دارو.</summary>
public sealed class IssueRefillUseCase
{
    private readonly IPrescriptionRepository _prescriptions;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public IssueRefillUseCase(IPrescriptionRepository prescriptions, IUnitOfWork unitOfWork,
        ICurrentUser currentUser)
    {
        _prescriptions = prescriptions;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task<PrescriptionDto> ExecuteAsync(Guid prescriptionId, Guid itemId,
        CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.CareWrite);

        var prescription = await _prescriptions.GetByIdAsync(prescriptionId, cancellationToken)
            ?? throw new NotFoundException("نسخه پیدا نشد.");

        prescription.IssueRefill(itemId, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return CareMapper.ToDto(prescription);
    }
}
