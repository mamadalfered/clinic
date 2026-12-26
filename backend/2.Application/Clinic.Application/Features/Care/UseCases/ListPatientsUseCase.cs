using Clinic.Application.Common.Authorization;
using Clinic.Application.Common.Helpers;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Features.Care.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>فهرست بیماران با جست‌وجو روی نام، موبایل و کد ملی (منشی/پزشک).</summary>
public sealed class ListPatientsUseCase
{
    private const int MaxPageSize = 100;

    private readonly IPatientRepository _patients;
    private readonly ICurrentUser _currentUser;

    public ListPatientsUseCase(IPatientRepository patients, ICurrentUser currentUser)
    {
        _patients = patients;
        _currentUser = currentUser;
    }

    public async Task<PatientListDto> ExecuteAsync(string? search, int page, int pageSize,
        CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.CareRead);

        var safePage = page < 1 ? 1 : page;
        var safeSize = pageSize is < 1 or > MaxPageSize ? 20 : pageSize;

        var (items, total) = await _patients.ListAsync(search, (safePage - 1) * safeSize, safeSize,
            cancellationToken);

        var canPii = _currentUser.HasPermission(PermissionKeys.CarePii);
        return new PatientListDto
        {
            Items = items
                .Select(CareMapper.ToDto)
                .Select(dto => { dto.Mobile = Pii.Mask(dto.Mobile, canPii); return dto; })
                .ToList(),
            TotalCount = total,
            Page = safePage,
            PageSize = safeSize,
        };
    }
}
