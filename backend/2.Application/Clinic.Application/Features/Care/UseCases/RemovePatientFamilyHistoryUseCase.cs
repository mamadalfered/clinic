using Clinic.Application.Common.Authorization;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Core.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>حذف سابقهٔ بیماری خانوادگی.</summary>
public sealed class RemovePatientFamilyHistoryUseCase
{
    private readonly IClinicalRecordRepository _records;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public RemovePatientFamilyHistoryUseCase(IClinicalRecordRepository records, IUnitOfWork unitOfWork,
        ICurrentUser currentUser)
    {
        _records = records;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task ExecuteAsync(Guid historyId, CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.CareWrite);

        if (!await _records.RemoveFamilyHistoryAsync(historyId, cancellationToken))
            throw new NotFoundException("سابقهٔ خانوادگی پیدا نشد.");

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
