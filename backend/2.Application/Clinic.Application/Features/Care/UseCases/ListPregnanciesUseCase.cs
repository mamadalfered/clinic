using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Features.Care.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>فهرست بارداری‌های بیمار، هرکدام با ویزیت‌های مراقبتی‌اش.</summary>
public sealed class ListPregnanciesUseCase
{
    private readonly ISpecialtyRepository _specialty;
    private readonly ICurrentUser _currentUser;

    public ListPregnanciesUseCase(ISpecialtyRepository specialty, ICurrentUser currentUser)
    {
        _specialty = specialty;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<PregnancyDto>> ExecuteAsync(Guid patientId,
        CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.CareRead);

        var records = await _specialty.ListPregnanciesAsync(patientId, cancellationToken);
        var result = new List<PregnancyDto>(records.Count);

        foreach (var record in records)
        {
            var visits = await _specialty.ListPrenatalAsync(record.Id, cancellationToken);
            result.Add(CareMapper.ToDto(record, visits.Select(CareMapper.ToDto).ToList()));
        }

        return result;
    }
}
