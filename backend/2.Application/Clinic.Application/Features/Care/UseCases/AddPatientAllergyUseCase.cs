using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Core.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>افزودن حساسیت/آلرژی به پروندهٔ بیمار.</summary>
public sealed class AddPatientAllergyUseCase
{
    private readonly IPatientRepository _patients;
    private readonly IClinicalRecordRepository _records;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public AddPatientAllergyUseCase(IPatientRepository patients, IClinicalRecordRepository records,
        IUnitOfWork unitOfWork, ICurrentUser currentUser)
    {
        _patients = patients;
        _records = records;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task<PatientAllergyDto> ExecuteAsync(Guid patientId, PatientAllergyRequest request,
        CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.CareWrite);

        _ = await _patients.GetByIdAsync(patientId, cancellationToken)
            ?? throw new NotFoundException("بیمار پیدا نشد.");

        var allergy = PatientAllergy.Create(patientId, request.Substance, request.Severity,
            request.Note, DateTime.UtcNow);

        await _records.AddAllergyAsync(allergy, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return CareMapper.ToDto(allergy);
    }
}
