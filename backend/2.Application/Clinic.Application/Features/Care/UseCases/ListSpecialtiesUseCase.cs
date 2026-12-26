using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Features.Care.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>فهرست تخصص‌ها برای پنل (شامل غیرفعال‌ها).</summary>
public sealed class ListSpecialtiesUseCase
{
    private readonly IClinicSpecialtyRepository _specialties;
    private readonly ICurrentUser _currentUser;

    public ListSpecialtiesUseCase(IClinicSpecialtyRepository specialties, ICurrentUser currentUser)
    {
        _specialties = specialties;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<SpecialtyDto>> ExecuteAsync(CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.CareRead);
        var list = await _specialties.ListAsync(onlyActive: false, cancellationToken);
        return list.Select(CareMapper.ToDto).ToList();
    }
}
