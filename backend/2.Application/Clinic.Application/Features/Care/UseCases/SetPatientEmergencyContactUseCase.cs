using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Core.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>ثبت/پاک‌کردن تماس اضطراری بیمار.</summary>
public sealed class SetPatientEmergencyContactUseCase
{
    private readonly IPatientRepository _patients;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public SetPatientEmergencyContactUseCase(IPatientRepository patients, IUnitOfWork unitOfWork,
        ICurrentUser currentUser)
    {
        _patients = patients;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task<PatientDto> ExecuteAsync(Guid patientId, SetEmergencyContactRequest request,
        CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.CareWrite);

        var patient = await _patients.GetByIdAsync(patientId, cancellationToken)
            ?? throw new NotFoundException("بیمار پیدا نشد.");

        patient.SetEmergencyContact(request.EmergencyContact, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return CareMapper.ToDto(patient);
    }
}
