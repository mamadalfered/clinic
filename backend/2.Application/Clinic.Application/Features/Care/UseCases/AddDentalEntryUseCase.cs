using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Core.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>افزودن یک رکورد دندون‌نگاری به ویزیت.</summary>
public sealed class AddDentalEntryUseCase
{
    private readonly IEncounterRepository _encounters;
    private readonly ISpecialtyRepository _specialty;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public AddDentalEntryUseCase(IEncounterRepository encounters, ISpecialtyRepository specialty,
        IUnitOfWork unitOfWork, ICurrentUser currentUser)
    {
        _encounters = encounters;
        _specialty = specialty;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task<DentalEntryDto> ExecuteAsync(Guid encounterId, DentalEntryRequest request,
        CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.CareWrite);

        _ = await _encounters.GetByIdAsync(encounterId, cancellationToken)
            ?? throw new NotFoundException("ویزیت پیدا نشد.");

        var entry = DentalChartEntry.Create(encounterId, request.ToothNumber, request.Finding,
            request.Surface, request.Note, DateTime.UtcNow);

        await _specialty.AddDentalAsync(entry, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return CareMapper.ToDto(entry);
    }
}
