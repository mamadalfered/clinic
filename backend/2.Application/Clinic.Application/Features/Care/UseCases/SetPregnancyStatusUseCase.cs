using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Core.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>تغییر وضعیت بارداری (فعال/زایمان‌شده/بسته).</summary>
public sealed class SetPregnancyStatusUseCase
{
    private readonly ISpecialtyRepository _specialty;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public SetPregnancyStatusUseCase(ISpecialtyRepository specialty, IUnitOfWork unitOfWork,
        ICurrentUser currentUser)
    {
        _specialty = specialty;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task<PregnancyDto> ExecuteAsync(Guid pregnancyId, SetPregnancyStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.CareWrite);

        var record = await _specialty.GetPregnancyAsync(pregnancyId, cancellationToken)
            ?? throw new NotFoundException("سابقهٔ بارداری پیدا نشد.");

        record.SetStatus(request.Status, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return CareMapper.ToDto(record);
    }
}
