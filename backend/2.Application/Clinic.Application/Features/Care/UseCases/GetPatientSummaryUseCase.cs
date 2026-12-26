using Clinic.Application.Common.Authorization;
using Clinic.Application.Common.Helpers;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>
/// خلاصهٔ بالینی بیمار: مشخصات + آلرژی‌ها + بیماری‌های فعال + سابقهٔ خانوادگی +
/// پیوست‌ها. پزشک این را هنگام ویزیت/نسخه می‌بیند تا به آلرژی هشدار داده شود.
/// </summary>
public sealed class GetPatientSummaryUseCase
{
    private readonly IPatientRepository _patients;
    private readonly IClinicalRecordRepository _records;
    private readonly ICurrentUser _currentUser;

    public GetPatientSummaryUseCase(IPatientRepository patients, IClinicalRecordRepository records,
        ICurrentUser currentUser)
    {
        _patients = patients;
        _records = records;
        _currentUser = currentUser;
    }

    public async Task<PatientSummaryDto> ExecuteAsync(Guid patientId, CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.CareRead);

        var patient = await _patients.GetByIdAsync(patientId, cancellationToken)
            ?? throw new NotFoundException("بیمار پیدا نشد.");

        var allergies = await _records.ListAllergiesAsync(patientId, cancellationToken);
        var conditions = await _records.ListConditionsAsync(patientId, activeOnly: true, cancellationToken);
        var family = await _records.ListFamilyHistoriesAsync(patientId, cancellationToken);
        var attachments = await _records.ListAttachmentsAsync(patientId, cancellationToken);

        return new PatientSummaryDto
        {
            Patient = MaskedPatient(),
            Allergies = allergies.Select(CareMapper.ToDto).ToList(),
            Conditions = conditions.Select(CareMapper.ToDto).ToList(),
            FamilyHistories = family.Select(CareMapper.ToDto).ToList(),
            Attachments = attachments.Select(CareMapper.ToDto).ToList(),
        };

        PatientDto MaskedPatient()
        {
            var dto = CareMapper.ToDto(patient);
            dto.Mobile = Pii.Mask(dto.Mobile, _currentUser.HasPermission(PermissionKeys.CarePii));
            return dto;
        }
    }
}
