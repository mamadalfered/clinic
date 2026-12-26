namespace Clinic.Core.Interfaces.Services;

/// <summary>
/// کش کوتاه‌مدت پاسخ‌های عمومی سایت.
///
/// <para>
/// چرا در Core و بدون وابستگی: UseCase فقط «این داده را با این TTL بگیر یا بساز»
/// می‌خواهد و نباید بداند کش در حافظهٔ فرایند است یا توزیع‌شده. پیاده‌سازی
/// (<c>SiteCache</c>) در Infrastructure با <c>IMemoryCache</c> است.
/// </para>
/// <para>
/// ⚠️ فقط دادهٔ عمومی و بدون‌شخصی‌سازی کش می‌شود؛ کلید هرگز شناسهٔ کاربر ندارد.
/// </para>
/// </summary>
public interface ISiteCache
{
    /// <summary>
    /// خواندن از کش یا ساخت مقدار با <paramref name="factory"/> و ذخیره برای
    /// <paramref name="ttl"/>. درخواست‌های هم‌زمانِ یک کلید فقط یک بار می‌سازند.
    /// </summary>
    Task<T> GetOrCreateAsync<T>(string key, TimeSpan ttl,
        Func<CancellationToken, Task<T>> factory, CancellationToken cancellationToken = default)
        where T : class;

    /// <summary>
    /// بی‌اعتبارکردن همهٔ ورودی‌های کش سایت — پس از هر تغییر محتوای عمومی
    /// (بنر، استوری، مقاله، تنظیمات سایت).
    /// </summary>
    void InvalidateSite();
}
