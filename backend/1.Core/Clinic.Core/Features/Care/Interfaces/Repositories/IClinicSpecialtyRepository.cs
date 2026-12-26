using Clinic.Core.Features.Care.Entities;

namespace Clinic.Core.Features.Care.Interfaces.Repositories;

/// <summary>مخزن کاتالوگ تخصص‌ها (عمومی/دندان/زنان/…) — قابل‌مدیریت توسط مدیر.</summary>
public interface IClinicSpecialtyRepository
{
    Task<Specialty?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> ExistsByKeyAsync(string key, Guid? exceptId = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Specialty>> ListAsync(bool onlyActive, CancellationToken cancellationToken = default);

    Task AddAsync(Specialty specialty, CancellationToken cancellationToken = default);

    Task RemoveAsync(Specialty specialty, CancellationToken cancellationToken = default);
}
