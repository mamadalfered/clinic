using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Features.Care.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>فهرست عمومی تخصص‌های فعال (بدون مجوز) برای انتخاب بیمار.</summary>
public sealed class ListPublicSpecialtiesUseCase
{
    private readonly IClinicSpecialtyRepository _specialties;

    public ListPublicSpecialtiesUseCase(IClinicSpecialtyRepository specialties) => _specialties = specialties;

    public async Task<IReadOnlyList<SpecialtyDto>> ExecuteAsync(CancellationToken cancellationToken = default)
    {
        var list = await _specialties.ListAsync(onlyActive: true, cancellationToken);
        return list.Select(CareMapper.ToDto).ToList();
    }
}
