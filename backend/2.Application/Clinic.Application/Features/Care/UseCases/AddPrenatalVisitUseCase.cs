using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Core.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>افزودن ویزیت مراقبت بارداری.</summary>
public sealed class AddPrenatalVisitUseCase
{
    private readonly ISpecialtyRepository _specialty;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public AddPrenatalVisitUseCase(ISpecialtyRepository specialty, IUnitOfWork unitOfWork,
        ICurrentUser currentUser)
    {
        _specialty = specialty;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task<PrenatalVisitDto> ExecuteAsync(Guid pregnancyId, PrenatalVisitRequest request,
        CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.CareWrite);

        _ = await _specialty.GetPregnancyAsync(pregnancyId, cancellationToken)
            ?? throw new NotFoundException("سابقهٔ بارداری پیدا نشد.");

        var visit = PrenatalVisit.Create(pregnancyId, request.VisitDate, request.GestationalWeek,
            request.FundalHeightCm, request.FetalHeartBpm, request.Note, DateTime.UtcNow);

        await _specialty.AddPrenatalAsync(visit, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return CareMapper.ToDto(visit);
    }
}
