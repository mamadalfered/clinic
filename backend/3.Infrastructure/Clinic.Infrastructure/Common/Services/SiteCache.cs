using System.Collections.Concurrent;
using Microsoft.Extensions.Caching.Memory;
using Clinic.Core.Interfaces.Services;

namespace Clinic.Infrastructure.Common.Services;

/// <summary>
/// کش درون‌فرایندی پاسخ‌های عمومی سایت (<c>IMemoryCache</c>).
///
/// <para>
/// دو محافظ عمدی:
/// </para>
/// <list type="bullet">
/// <item>
/// <b>Single-flight:</b> برای هر کلید یک <see cref="SemaphoreSlim"/> است تا
/// هم‌زمانیِ چند درخواست روی کش خالی، کوئری سنگین را چند بار اجرا نکند
/// (thundering herd).
/// </item>
/// <item>
/// <b>نسخه‌دار:</b> کلید واقعی شامل شمارهٔ نسخه است؛ <see cref="InvalidateSite"/>
/// نسخه را یک واحد بالا می‌برد و همهٔ ورودی‌های قبلی بی‌دسترس می‌شوند — بدون
/// پیمایش کلیدها که <c>IMemoryCache</c> از آن پشتیبانی نمی‌کند.
/// </item>
/// </list>
/// <para>
/// ⚠️ این کش تک‌نمونه‌ای (Singleton) است و فقط دادهٔ عمومی را نگه می‌دارد؛
/// با چند نمونهٔ API، هر نمونه کش خودش را دارد و بی‌اعتبارسازی محلی است. برای
/// توزیع واقعی باید Redis/HybridCache جای این پیاده‌سازی بنشیند.
/// </para>
/// </summary>
public sealed class SiteCache : ISiteCache
{
    /// <summary>سقف TTL — هیچ ورودی بیش از این تازه نمی‌ماند، حتی با اشتباه فراخوان.</summary>
    private static readonly TimeSpan MaxTtl = TimeSpan.FromMinutes(10);

    private readonly IMemoryCache _cache;
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _gates = new(StringComparer.Ordinal);

    private long _version;

    public SiteCache(IMemoryCache cache) => _cache = cache;

    public async Task<T> GetOrCreateAsync<T>(string key, TimeSpan ttl,
        Func<CancellationToken, Task<T>> factory, CancellationToken cancellationToken = default)
        where T : class
    {
        if (ttl <= TimeSpan.Zero || ttl > MaxTtl)
            ttl = MaxTtl;

        var cacheKey = BuildKey(key);

        if (_cache.TryGetValue(cacheKey, out T? cached) && cached is not null)
            return cached;

        var gate = _gates.GetOrAdd(key, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(cancellationToken);

        try
        {
            if (_cache.TryGetValue(cacheKey, out cached) && cached is not null)
                return cached;

            var value = await factory(cancellationToken);

            _cache.Set(cacheKey, value, new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = ttl,
                Size = 1,
            });

            return value;
        }
        finally
        {
            gate.Release();
        }
    }

    public void InvalidateSite() => Interlocked.Increment(ref _version);

    private string BuildKey(string key) =>
        $"site:v{Interlocked.Read(ref _version)}:{key}";
}
