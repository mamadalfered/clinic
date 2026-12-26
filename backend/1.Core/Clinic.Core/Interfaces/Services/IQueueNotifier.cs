namespace Clinic.Core.Interfaces.Services;

/// <summary>
/// انتزاع اطلاع‌رسانی تغییر صف به کلاینت‌های زنده (پنل منشی/پزشک و نمایشگر سالن).
///
/// <para>
/// لایهٔ Application فقط به این رابط وابسته است و هیچ آگاهی از SignalR/HTTP ندارد
/// (پیروی از Clean Architecture). پیاده‌سازی با <c>IHubContext</c> در لایهٔ Endpoints قرار می‌گیرد.
/// فراخوانی‌ها fail-safe‌اند: خطای ارسال هرگز جریان اصلی ثبت نوبت را نمی‌شکند.
/// </para>
/// </summary>
public interface IQueueNotifier
{
    /// <summary>
    /// سیگنال «صف این پزشک تغییر کرد» را برای همهٔ مشترکین گروه آن پزشک می‌فرستد.
    /// بدنهٔ سبک است (فقط <paramref name="reason"/> برای لاگ/دیباگ)؛ سمت کلاینت با دریافت رویداد،
    /// داده را دوباره وادار به واکشی (invalidate) می‌کند — همان مدل polling، فقط بلادرنگ.
    /// </summary>
    Task QueueChangedAsync(Guid doctorId, string reason, CancellationToken cancellationToken = default);
}
