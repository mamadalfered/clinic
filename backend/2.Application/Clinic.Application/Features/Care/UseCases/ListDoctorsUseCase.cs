using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Features.Care.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>فهرست پزشکان کلینیک، با فیلتر تخصص.</summary>
public sealed class ListDoctorsUseCase
{
    private readonly IDoctorRepository _doctors;
    private readonly ICurrentUser _currentUser;

    public ListDoctorsUseCase(IDoctorRepository doctors, ICurrentUser currentUser)
    {
        _doctors = doctors;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<DoctorDto>> ExecuteAsync(string? specialty, bool? onlyActive,
        CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.CareRead);

        var doctors = await _doctors.ListAsync(specialty, onlyActive == true, cancellationToken);

        return doctors.Select(CareMapper.ToDto).ToList();
    }
}
