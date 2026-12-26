using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>تاریخچهٔ ویزیت‌های یک بیمار (با نام پزشک).</summary>
public sealed class ListPatientEncountersUseCase
{
    private readonly IEncounterRepository _encounters;
    private readonly IPatientRepository _patients;
    private readonly IDoctorRepository _doctors;
    private readonly ICurrentUser _currentUser;

    public ListPatientEncountersUseCase(IEncounterRepository encounters, IPatientRepository patients,
        IDoctorRepository doctors, ICurrentUser currentUser)
    {
        _encounters = encounters;
        _patients = patients;
        _doctors = doctors;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<EncounterDto>> ExecuteAsync(Guid patientId,
        CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.CareRead);

        _ = await _patients.GetByIdAsync(patientId, cancellationToken)
            ?? throw new NotFoundException("بیمار پیدا نشد.");

        var encounters = await _encounters.ListByPatientAsync(patientId, cancellationToken);
        var doctorNames = (await _doctors.ListAsync(null, false, cancellationToken))
            .ToDictionary(d => d.Id, d => d.FullName);

        return encounters
            .Select(e => CareMapper.ToDto(e, doctorNames.TryGetValue(e.DoctorId, out var name) ? name : string.Empty))
            .ToList();
    }
}
