using System.Text.Json.Serialization;

namespace Clinic.Application.Common.DTOs;

/// <summary>
/// قرارداد یکسان پاسخ همهٔ APIها — فرانت‌اند فقط باید همین ساختار را بشناسد.
///
/// <code>
///   موفق: { success: true,  message: "...", data: {...} }
///   خطا:  { success: false, message: "...", errors: ["..."], correlationId: "..." }
/// </code>
///
/// <para>
/// ⚠️ هر Endpoint تازه باید از <c>ApiResponseHelper</c> استفاده کند، نه
/// <c>Ok(...)</c> خام؛ وگرنه فرانت مجبور می‌شود دو قرارداد را هم‌زمان پشتیبانی
/// کند و دیر یا زود یکی را فراموش می‌کند.
/// </para>
/// </summary>
public class ApiResponse
{
    public bool Success { get; set; }

    /// <summary>پیام قابل نمایش به کاربر — با زبان درخواست (`Accept-Language`) ترجمه می‌شود.</summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>توضیح فنی — فقط در محیط توسعه پر می‌شود.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Details { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public object? Data { get; set; }

    /// <summary>خطاهای اعتبارسنجی — برای نمایش کنار فیلدهای فرم.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<string>? Errors { get; set; }

    /// <summary>شناسهٔ ردیابی درخواست برای پیگیری در لاگ‌ها.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? CorrelationId { get; set; }
}

/// <summary>پاسخ موفق با دادهٔ نوع‌دار.</summary>
public class ApiResponse<T> : ApiResponse
{
    public new T? Data { get; set; }
}
