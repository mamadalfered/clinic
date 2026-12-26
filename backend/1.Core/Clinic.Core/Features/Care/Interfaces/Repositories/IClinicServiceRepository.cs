using Clinic.Core.Features.Care.Entities;

namespace Clinic.Core.Features.Care.Interfaces.Repositories;

public interface IClinicServiceRepository
{
    Task<ClinicService?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ClinicService>> ListAsync(string? specialty, bool onlyActive,
        CancellationToken cancellationToken = default);

    /// <summary>تعداد خدمات متصل به یک کلید تخصص (برای جلوگیری از حذف تخصص در حال استفاده).</summary>
    Task<int> CountBySpecialtyAsync(string key, CancellationToken cancellationToken = default);

    Task AddAsync(ClinicService service, CancellationToken cancellationToken = default);
}
