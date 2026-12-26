using Clinic.Core.Features.Auth.Entities;

namespace Clinic.Core.Features.Auth.Interfaces.Repositories;

/// <summary>
/// مخزن کاربر — فقط دسترسی داده؛ هیچ منطق کسب‌وکاری این‌جا نیست.
/// قاعده: مخزن هرگز <c>SaveChangesAsync</c> صدا نمی‌زند (فقط Unit of Work).
/// </summary>
public interface IUserRepository
{
    /// <summary>کاربر با نقش‌هایش — برای ورود و ساخت توکن.</summary>
    Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);

    /// <summary>کاربر با موبایل نرمال‌شده — مسیر ورود OTP (ADR-015).</summary>
    Task<User?> GetByMobileAsync(string mobile, CancellationToken cancellationToken = default);

    Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<User>> ListByIdsAsync(IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken = default);

    Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default);

    /// <summary>تعداد کاربران فعال — آمار عمومی سایت (بدون دادهٔ شخصی).</summary>
    Task<int> CountActiveAsync(CancellationToken cancellationToken = default);

    Task<bool> MobileExistsAsync(string mobile, CancellationToken cancellationToken = default);

    Task AddAsync(User user, CancellationToken cancellationToken = default);

    /// <summary>فهرست صفحه‌بندی‌شدهٔ کاربران برای پنل مدیریت.</summary>
    Task<(IReadOnlyList<User> Items, int TotalCount)> ListAsync(string? search,
        bool? isActive, int skip, int take, CancellationToken cancellationToken = default);

    /// <summary>حذف نقش — ثبت صریح <c>Deleted</c> در مخزن.</summary>
    Task RemoveRoleAsync(UserRole role, CancellationToken cancellationToken = default);

    /// <summary>
    /// افزودن نقش به کاربر با ثبت صریح <c>Added</c> در مخزن.
    /// ⚠️ افزودن به مجموعهٔ ناوبری کافی نیست؛ EF کلید از پیش تعیین‌شده را
    /// «موجود» فرض می‌کند و UPDATE روی ردیف ناموجود می‌زند.
    /// </summary>
    Task AssignRoleAsync(UserRole role, CancellationToken cancellationToken = default);

    /// <summary>صف درخواست‌های نقش ثبت‌نام (pending/inactive) برای پنل مدیریت.</summary>
    Task<(IReadOnlyList<UserRole> Items, int TotalCount)> ListRoleRequestsAsync(
        string? status, string? role, string? search, int skip, int take,
        CancellationToken cancellationToken = default);

    Task<UserRole?> GetRoleAssignmentAsync(Guid id,
        CancellationToken cancellationToken = default);

    /// <summary>ذخیرهٔ توکن تازه — بدون SaveChanges (کار Unit of Work است).</summary>
    Task AddRefreshTokenAsync(RefreshToken token, CancellationToken cancellationToken = default);

    /// <summary>توکن بر اساس هش — با کاربر و نقش‌هایش.</summary>
    Task<RefreshToken?> GetRefreshTokenByHashAsync(string tokenHash,
        CancellationToken cancellationToken = default);

    /// <summary>همهٔ توکن‌های فعال کاربر — برای باطل‌کردن دسته‌جمعی.</summary>
    Task<IReadOnlyList<RefreshToken>> GetActiveRefreshTokensAsync(Guid userId,
        CancellationToken cancellationToken = default);
}
