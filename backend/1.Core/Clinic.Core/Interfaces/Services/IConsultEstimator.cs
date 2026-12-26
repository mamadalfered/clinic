namespace Clinic.Core.Interfaces.Services;

/// <summary>
/// تخمین مدت ویزیت (دقیقه) از شکایت بیمار. پیاده‌سازی می‌تواند یک مدل زبانی
/// (Qwen/DeepSeek سازگار با OpenAI) باشد؛ در صورت غیرفعال/خطا/null برمی‌گرداند تا
/// فراخوان از fallback غیر-AI استفاده کند. هرگز نباید صف را بلاک کند.
/// </summary>
public interface IConsultEstimator
{
    /// <summary>آیا مدل فعال است؟ (برای تصمیم fallback و نمایش در UI).</summary>
    bool IsEnabled { get; }

    /// <summary>
    /// تخمین دقیقهٔ ویزیت. مقدار خارج از بازهٔ معتبر یا خطا ⇒ null.
    /// </summary>
    /// <param name="complaint">متن شکایت (بدون اطلاعات هویتی).</param>
    /// <param name="ageGroup">گروه سنی اختیاری (child/adult/elder).</param>
    /// <param name="isFollowUp">پیگیری بودن (معمولاً کوتاه‌تر).</param>
    Task<int?> EstimateMinutesAsync(string? complaint, string? ageGroup, bool isFollowUp,
        CancellationToken cancellationToken = default);
}
