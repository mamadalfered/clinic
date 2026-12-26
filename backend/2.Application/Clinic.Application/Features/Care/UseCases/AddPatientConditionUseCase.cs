using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Core.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>افزودن بیماری مزمن/زمینه به پروندهٔ بیمار.</summary>
public sealed class AddPatientConditionUseCase
{
    private readonly IPatientRepository _patients;
    private readonly IClinicalRecordRepository _records;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public AddPatientConditionUseCase(IPatientRepository patients, IClinicalRecordRepository records,
        IUnitOfWork unitOfWork, ICurrentUser currentUser)
    {
        _patients = patients;
        _records = records;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task<PatientConditionDto> ExecuteAsync(Guid patientId, PatientConditionRequest request,
        CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.CareWrite);

        _ = await _patients.GetByIdAsync(patientId, cancellationToken)
            ?? throw new NotFoundException("بیمار پیدا نشد.");

        var condition = PatientCondition.Create(patientId, request.Name, request.SinceDate,
            request.Note, DateTime.UtcNow);

        await _records.AddConditionAsync(condition, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return CareMapper.ToDto(condition);
    }
}
