using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Core.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>افزودن پزشک به کلینیک.</summary>
public sealed class CreateDoctorUseCase
{
    private readonly IDoctorRepository _doctors;
    private readonly IClinicSpecialtyRepository _specialties;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public CreateDoctorUseCase(IDoctorRepository doctors, IClinicSpecialtyRepository specialties,
        IUnitOfWork unitOfWork, ICurrentUser currentUser)
    {
        _doctors = doctors;
        _specialties = specialties;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task<DoctorDto> ExecuteAsync(DoctorRequest request,
        CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.CareWrite);

        if (!CareSpecialties.IsValid(request.Specialty)
            && !await _specialties.ExistsByKeyAsync((request.Specialty ?? string.Empty).Trim().ToLowerInvariant(), null, cancellationToken))
            throw new AppValidationException("تخصص نامعتبر یا ناشناخته است.");

        var doctor = Doctor.Create(request.FullName, request.Specialty, request.Mobile,
            request.MedicalCode, request.VisitFee, request.Note, DateTime.UtcNow);

        await _doctors.AddAsync(doctor, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return CareMapper.ToDto(doctor);
    }
}
