using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Core.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>ثبت ویزیت/مراجعهٔ بالینی برای یک بیمار.</summary>
public sealed class CreateEncounterUseCase
{
    private readonly IEncounterRepository _encounters;
    private readonly IPatientRepository _patients;
    private readonly IDoctorRepository _doctors;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public CreateEncounterUseCase(IEncounterRepository encounters, IPatientRepository patients,
        IDoctorRepository doctors, IUnitOfWork unitOfWork, ICurrentUser currentUser)
    {
        _encounters = encounters;
        _patients = patients;
        _doctors = doctors;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task<EncounterDto> ExecuteAsync(Guid patientId, EncounterRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = _currentUser.RequirePermission(PermissionKeys.CareWrite);

        _ = await _patients.GetByIdAsync(patientId, cancellationToken)
            ?? throw new NotFoundException("بیمار پیدا نشد.");
        var doctor = await _doctors.GetByIdAsync(request.DoctorId, cancellationToken)
            ?? throw new NotFoundException("پزشک پیدا نشد.");

        var encounter = Encounter.Create(patientId, doctor.Id, request.AppointmentId,
            request.ChiefComplaint, request.HeightCm, request.WeightKg, request.BloodPressure,
            request.TemperatureC, request.Pulse, request.Examination, request.Diagnosis,
            request.IcdCode, request.Plan, request.FollowUpDate, userId, DateTime.UtcNow);

        await _encounters.AddAsync(encounter, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return CareMapper.ToDto(encounter, doctor.FullName);
    }
}
