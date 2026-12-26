using Clinic.Core.Features.Auth.Entities;

namespace Clinic.Core.Features.Auth.Interfaces.Repositories;

/// <summary>
/// مخزن کدهای یک‌بارمصرف. فقط آخرین کد هر (موبایل، هدف) معتبر است.
/// </summary>
public interface IOtpCodeRepository
{
    /// <summary>
    /// آخرین کدِ استفاده‌نشده و منقضی‌نشده برای این موبایل و هدف.
    /// ⚠️ کدهای باطل‌شده هم برگردانده می‌شوند (Attempts پر) تا UseCase
    /// بتواند «تلاش بیش از حد» را از «کد اشتباه» تفکیک کند؛ فیلترِ
    /// استفاده‌نشده/منقضی در UseCase است.
    /// </summary>
    Task<OtpCode?> GetLatestAsync(string mobile, string purpose,
        CancellationToken cancellationToken = default);

    Task AddAsync(OtpCode code, CancellationToken cancellationToken = default);
}

/// <summary>درخواست‌های تغییر حساس — صف تأیید سوپرادمین.</summary>
public interface ISensitiveChangeRequestRepository
{
    Task<SensitiveChangeRequest?> GetByIdAsync(Guid id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SensitiveChangeRequest>> ListByOwnerAsync(Guid ownerId,
        CancellationToken cancellationToken = default);

    Task AddAsync(SensitiveChangeRequest request, CancellationToken cancellationToken = default);
}
