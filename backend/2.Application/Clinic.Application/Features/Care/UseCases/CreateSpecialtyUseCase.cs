using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Core.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>افزودن تخصص تازه به کاتالوگ.</summary>
public sealed class CreateSpecialtyUseCase
{
    private readonly IClinicSpecialtyRepository _specialties;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public CreateSpecialtyUseCase(IClinicSpecialtyRepository specialties, IUnitOfWork unitOfWork,
        ICurrentUser currentUser)
    {
        _specialties = specialties;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task<SpecialtyDto> ExecuteAsync(SpecialtyCreateRequest request,
        CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.SpecialtiesManage);

        var key = (request.Key ?? string.Empty).Trim().ToLowerInvariant();
        if (await _specialties.ExistsByKeyAsync(key, null, cancellationToken))
            throw new AppValidationException("تخصصی با این کلید از قبل وجود دارد.");

        var specialty = Specialty.Create(key, request.Title, request.Icon, request.SortOrder, DateTime.UtcNow);

        await _specialties.AddAsync(specialty, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return CareMapper.ToDto(specialty);
    }
}
