using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Core.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>ویرایش پروفایل پزشک و فعال/غیرفعال کردن او.</summary>
public sealed class UpdateDoctorUseCase
{
    private readonly IDoctorRepository _doctors;
    private readonly IClinicSpecialtyRepository _specialties;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public UpdateDoctorUseCase(IDoctorRepository doctors, IClinicSpecialtyRepository specialties,
        IUnitOfWork unitOfWork, ICurrentUser currentUser)
    {
        _doctors = doctors;
        _specialties = specialties;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task<DoctorDto> ExecuteAsync(Guid id, DoctorRequest request, bool? isActive,
        CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.CareWrite);

        if (!CareSpecialties.IsValid(request.Specialty)
            && !await _specialties.ExistsByKeyAsync((request.Specialty ?? string.Empty).Trim().ToLowerInvariant(), null, cancellationToken))
            throw new AppValidationException("تخصص نامعتبر یا ناشناخته است.");

        var doctor = await _doctors.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("پزشک پیدا نشد.");

        var now = DateTime.UtcNow;

        doctor.Update(request.FullName, request.Specialty, request.Mobile, request.MedicalCode,
            request.VisitFee, request.Note, now);

        if (isActive is { } active && active != doctor.IsActive)
            doctor.SetActive(active, now);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return CareMapper.ToDto(doctor);
    }
}
