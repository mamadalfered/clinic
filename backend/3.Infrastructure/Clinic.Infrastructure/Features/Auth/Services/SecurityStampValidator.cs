using Microsoft.Extensions.Caching.Memory;
using Clinic.Core.Common.Security;
using Clinic.Core.Features.Auth.Interfaces.Repositories;

namespace Clinic.Infrastructure.Features.Auth.Services;

/// <summary>
/// اعتبارسنجی SecurityStamp با کش کوتاه‌مدت در حافظه.
///
/// <para>
/// stamp فعلی هر کاربر به‌ازای هر درخواست از دیتابیس خوانده نمی‌شود؛ نتیجه تا
/// <see cref="Ttl"/> کش می‌ماند و هنگام ابطال نشست/تغییر نقش با
/// <see cref="Invalidate"/> بی‌درنگ حذف می‌شود. روی تک‌نود، ابطال فوری است؛ در
/// چند-نودی تا TTL کش هر نود ممکن است توکن قدیمی بماند (برای ابطال همگانی،
/// کش توزیع‌شده لازم است). (ADR-032)
/// </para>
/// </summary>
public sealed class SecurityStampValidator : ISecurityStampValidator
{
    private static readonly TimeSpan Ttl = TimeSpan.FromMinutes(10);

    private readonly IUserRepository _users;
    private readonly IMemoryCache _cache;

    public SecurityStampValidator(IUserRepository users, IMemoryCache cache)
    {
        _users = users;
        _cache = cache;
    }

    private static string CacheKey(Guid userId) => $"sst:{userId:N}";

    public async Task<bool> IsValidAsync(Guid userId, string? tokenStamp,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(tokenStamp))
            return false;

        if (!_cache.TryGetValue(CacheKey(userId), out string? current))
        {
            var user = await _users.GetByIdAsync(userId, cancellationToken);

            // کاربر حذف‌شده → stamp ندارد → توکن باطل. رشتهٔ خالی کش می‌شود تا
            // برای کاربرِ نبود، هر درخواست دوباره به دیتابیس نرود.
            current = user?.SecurityStamp ?? string.Empty;

            _cache.Set(CacheKey(userId), current, new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = Ttl,
                Size = 1, // حافظهٔ کش با SizeLimit محدود شده؛ هر ورودی باید اندازه داشته باشد.
            });
        }

        return !string.IsNullOrEmpty(current)
               && string.Equals(current, tokenStamp, StringComparison.Ordinal);
    }

    public void Invalidate(Guid userId) => _cache.Remove(CacheKey(userId));
}
