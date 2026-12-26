using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Core.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>تعریف خدمت تازه (ویزیت، سونوگرافی، جرم‌گیری…).</summary>
public sealed class CreateServiceUseCase
{
    private readonly IClinicServiceRepository _services;
    private readonly IClinicSpecialtyRepository _specialties;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public CreateServiceUseCase(IClinicServiceRepository services, IClinicSpecialtyRepository specialties,
        IUnitOfWork unitOfWork, ICurrentUser currentUser)
    {
        _services = services;
        _specialties = specialties;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task<ClinicServiceDto> ExecuteAsync(ClinicServiceRequest request,
        CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.CareWrite);

        var specialtyKey = (request.Specialty ?? string.Empty).Trim().ToLowerInvariant();
        if (specialtyKey.Length > 0 && !CareSpecialties.IsValid(specialtyKey)
            && !await _specialties.ExistsByKeyAsync(specialtyKey, null, cancellationToken))
            throw new AppValidationException("تخصص نامعتبر یا ناشناخته است.");

        var service = ClinicService.Create(request.Name, request.Specialty, request.DurationMinutes,
            request.Price, request.DepositAmount, DateTime.UtcNow);

        await _services.AddAsync(service, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return CareMapper.ToDto(service);
    }
}
