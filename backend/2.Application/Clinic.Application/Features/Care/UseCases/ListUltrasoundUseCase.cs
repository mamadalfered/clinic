using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Features.Care.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>فهرست گزارش‌های سونوگرافی بیمار.</summary>
public sealed class ListUltrasoundUseCase
{
    private readonly ISpecialtyRepository _specialty;
    private readonly ICurrentUser _currentUser;

    public ListUltrasoundUseCase(ISpecialtyRepository specialty, ICurrentUser currentUser)
    {
        _specialty = specialty;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<UltrasoundDto>> ExecuteAsync(Guid patientId,
        CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.CareRead);
        var reports = await _specialty.ListUltrasoundAsync(patientId, cancellationToken);
        return reports.Select(CareMapper.ToDto).ToList();
    }
}
