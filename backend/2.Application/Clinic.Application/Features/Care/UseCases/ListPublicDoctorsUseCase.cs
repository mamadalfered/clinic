using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Features.Care.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>فهرست عمومی پزشکان فعال (بدون مجوز) برای انتخاب بیمار.</summary>
public sealed class ListPublicDoctorsUseCase
{
    private readonly IDoctorRepository _doctors;

    public ListPublicDoctorsUseCase(IDoctorRepository doctors) => _doctors = doctors;

    public async Task<IReadOnlyList<DoctorDto>> ExecuteAsync(string? specialty,
        CancellationToken cancellationToken = default)
    {
        var doctors = await _doctors.ListAsync(specialty, onlyActive: true, cancellationToken);
        return doctors.Select(CareMapper.ToDto).ToList();
    }
}
