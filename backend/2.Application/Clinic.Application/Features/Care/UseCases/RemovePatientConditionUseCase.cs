using Clinic.Application.Common.Authorization;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Core.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>حذف بیماری مزمن/زمینه از پروندهٔ بیمار.</summary>
public sealed class RemovePatientConditionUseCase
{
    private readonly IClinicalRecordRepository _records;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public RemovePatientConditionUseCase(IClinicalRecordRepository records, IUnitOfWork unitOfWork,
        ICurrentUser currentUser)
    {
        _records = records;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task ExecuteAsync(Guid conditionId, CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.CareWrite);

        if (!await _records.RemoveConditionAsync(conditionId, cancellationToken))
            throw new NotFoundException("بیماری پیدا نشد.");

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
