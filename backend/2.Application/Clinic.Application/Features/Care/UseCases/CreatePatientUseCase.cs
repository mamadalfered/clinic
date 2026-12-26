using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Core.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>ثبت بیمار تازه توسط منشی (بیمار حضوری).</summary>
public sealed class CreatePatientUseCase
{
    private readonly IPatientRepository _patients;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public CreatePatientUseCase(IPatientRepository patients, IUnitOfWork unitOfWork,
        ICurrentUser currentUser)
    {
        _patients = patients;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task<PatientDto> ExecuteAsync(PatientRequest request,
        CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.CareWrite);

        var mobile = Patient.NormalizeMobile(request.Mobile);

        if (await _patients.GetByMobileAsync(mobile, cancellationToken) is not null)
            throw new AppValidationException("بیماری با این شمارهٔ موبایل از قبل ثبت شده است.");

        var patient = Patient.Create(request.FullName, mobile, request.NationalCode,
            request.BirthDate, request.Gender, request.Note, DateTime.UtcNow);

        await _patients.AddAsync(patient, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return CareMapper.ToDto(patient);
    }
}
