namespace Clinic.Application.Common.Pagination;

/// <summary>
/// یک سبد شمارنده برای فیلترهای فهرست.
///
/// <para>
/// ⚠️ چرا شمارنده از سرور می‌آید: در UI عبارت‌هایی مثل «۲۸ دامداری» یا
/// «۳٬۴۸۲ کاربر» دیده می‌شود. اگر فرانت آن‌ها را از طول فهرست صفحهٔ جاری
/// بسازد، با صفحه‌بندی و فیلتر اشتباه می‌شود؛ این اعداد باید از همان کوئری
/// سرور بیایند (ADR-019).
/// </para>
/// </summary>
public sealed class FacetDto
{
    /// <summary>کلید پایدار فیلتر (مثلاً <c>dairy</c> یا شناسهٔ استان).</summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>برچسب نمایشی (فارسی).</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>تعداد رکوردهای منطبق در همان سبد.</summary>
    public int Count { get; set; }
}
