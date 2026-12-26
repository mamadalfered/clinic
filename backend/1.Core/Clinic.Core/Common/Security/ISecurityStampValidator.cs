namespace Clinic.Core.Common.Security;

/// <summary>
/// اعتبارسنجی <c>SecurityStamp</c> توکن در برابر مقدار فعلی کاربر.
///
/// <para>
/// چون مجوزها و هویت داخل Access Token امضا می‌شوند، تنها راه باطل‌کردن فوری
/// یک توکنِ هنوز-معتبر، مقایسهٔ stamp آن با مقدار فعلی کاربر است. اگر فرق کند،
/// درخواست باید ۴۰۱ بگیرد. نتیجهٔ stamp فعلی کوتاه‌مدت کش می‌شود و با
/// <see cref="Invalidate"/> بی‌درنگ نامعتبر می‌شود (مثلاً هنگام ابطال نشست یا
/// تغییر نقش). (ADR-032)
/// </para>
/// </summary>
public interface ISecurityStampValidator
{
    /// <summary>آیا stampِ داخل توکن با stamp فعلی کاربر یکسان است.</summary>
    Task<bool> IsValidAsync(Guid userId, string? tokenStamp, CancellationToken cancellationToken = default);

    /// <summary>حذف کش stamp یک کاربر تا تغییر بلافاصله اعمال شود.</summary>
    void Invalidate(Guid userId);
}
