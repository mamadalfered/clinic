using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Features.Care.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>فهرست رکوردهای دندون‌نگاری یک ویزیت.</summary>
public sealed class ListDentalEntriesUseCase
{
    private readonly ISpecialtyRepository _specialty;
    private readonly ICurrentUser _currentUser;

    public ListDentalEntriesUseCase(ISpecialtyRepository specialty, ICurrentUser currentUser)
    {
        _specialty = specialty;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<DentalEntryDto>> ExecuteAsync(Guid encounterId,
        CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.CareRead);
        var entries = await _specialty.ListDentalAsync(encounterId, cancellationToken);
        return entries.Select(CareMapper.ToDto).ToList();
    }
}
