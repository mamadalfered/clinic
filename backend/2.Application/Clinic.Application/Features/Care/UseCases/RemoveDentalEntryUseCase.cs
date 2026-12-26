using Clinic.Application.Common.Authorization;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Core.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>حذف یک رکورد دندون‌نگاری.</summary>
public sealed class RemoveDentalEntryUseCase
{
    private readonly ISpecialtyRepository _specialty;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public RemoveDentalEntryUseCase(ISpecialtyRepository specialty, IUnitOfWork unitOfWork,
        ICurrentUser currentUser)
    {
        _specialty = specialty;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task ExecuteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.CareWrite);
        if (!await _specialty.RemoveDentalAsync(id, cancellationToken))
            throw new NotFoundException("رکورد دندان پیدا نشد.");
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
