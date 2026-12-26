using Clinic.Core.Features.Files.Entities;

namespace Clinic.Application.Features.Files.DTOs;

/// <summary>
/// نمای فایل آپلودشده.
/// <para>
/// ⚠️ <c>StorageKey</c> هرگز بیرون نمی‌رود: کلید داخلی Storage است و افشایش
/// ساختار پوشه‌ها را لو می‌دهد. فرانت فقط <c>Url</c> را می‌شناسد.
/// </para>
/// </summary>
public sealed class MediaFileDto
{
    public Guid Id { get; set; }
    public string Kind { get; set; } = string.Empty;
    public string Visibility { get; set; } = string.Empty;
    public string OriginalName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }

    /// <summary>آدرس عمومی دریافت فایل — همان چیزی که در <c>img src</c> می‌نشیند.</summary>
    public string Url { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// ورودی آپلود — Stream از <c>IFormFile</c> در API پر می‌شود.
/// </summary>
public sealed class UploadFileRequest
{
    public Stream? Content { get; set; }
    public string? FileName { get; set; }
    public string? ContentType { get; set; }

    /// <summary>پیش‌فرض <c>Public</c>؛ مدارک و پیوست‌های حساس باید <c>Private</c> بفرستند.</summary>
    public MediaVisibility Visibility { get; set; } = MediaVisibility.Public;
}
