using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Features.Care.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>تاریخچهٔ دارویی بیمار (جمع اقلام نسخه across encounters).</summary>
public sealed class GetPatientMedicationsUseCase
{
    private readonly IPrescriptionRepository _prescriptions;
    private readonly ICurrentUser _currentUser;

    public GetPatientMedicationsUseCase(IPrescriptionRepository prescriptions, ICurrentUser currentUser)
    {
        _prescriptions = prescriptions;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<MedicationRecordDto>> ExecuteAsync(Guid patientId, int take = 100,
        CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.CareRead);
        var rows = await _prescriptions.ListMedicationsByPatientAsync(patientId, take, cancellationToken);
        return rows
            .Select(r => new MedicationRecordDto
            {
                EncounterId = r.EncounterId,
                DrugName = r.DrugName,
                Dose = r.Dose,
                Frequency = r.Frequency,
                DurationDays = r.DurationDays,
                IssuedAt = r.IssuedAt,
            })
            .ToList();
    }
}
