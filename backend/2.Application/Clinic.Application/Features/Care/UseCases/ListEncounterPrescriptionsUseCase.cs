using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Features.Care.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>نسخه‌های یک ویزیت.</summary>
public sealed class ListEncounterPrescriptionsUseCase
{
    private readonly IPrescriptionRepository _prescriptions;
    private readonly ICurrentUser _currentUser;

    public ListEncounterPrescriptionsUseCase(IPrescriptionRepository prescriptions, ICurrentUser currentUser)
    {
        _prescriptions = prescriptions;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<PrescriptionDto>> ExecuteAsync(Guid encounterId,
        CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.CareRead);

        var prescriptions = await _prescriptions.ListByEncounterAsync(encounterId, cancellationToken);
        return prescriptions.Select(CareMapper.ToDto).ToList();
    }
}
