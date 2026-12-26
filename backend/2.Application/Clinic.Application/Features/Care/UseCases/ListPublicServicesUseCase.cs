using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Features.Care.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>فهرست عمومی خدمات فعال (بدون مجوز) برای انتخاب بیمار.</summary>
public sealed class ListPublicServicesUseCase
{
    private readonly IClinicServiceRepository _services;

    public ListPublicServicesUseCase(IClinicServiceRepository services) => _services = services;

    public async Task<IReadOnlyList<ClinicServiceDto>> ExecuteAsync(string? specialty,
        CancellationToken cancellationToken = default)
    {
        var services = await _services.ListAsync(specialty, onlyActive: true, cancellationToken);
        return services.Select(CareMapper.ToDto).ToList();
    }
}
