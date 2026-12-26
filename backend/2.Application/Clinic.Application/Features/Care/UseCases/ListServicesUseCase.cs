using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Features.Care.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>فهرست خدمات قابل رزرو.</summary>
public sealed class ListServicesUseCase
{
    private readonly IClinicServiceRepository _services;
    private readonly ICurrentUser _currentUser;

    public ListServicesUseCase(IClinicServiceRepository services, ICurrentUser currentUser)
    {
        _services = services;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<ClinicServiceDto>> ExecuteAsync(string? specialty, bool? onlyActive,
        CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.CareRead);

        var services = await _services.ListAsync(specialty, onlyActive == true, cancellationToken);

        return services.Select(CareMapper.ToDto).ToList();
    }
}
