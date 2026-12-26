namespace Clinic.Core.Interfaces.Services;

/// <summary>نتیجهٔ ذخیرهٔ محتوا در Storage.</summary>
public sealed record StoredFile(string StorageKey, long SizeBytes);

/// <summary>
/// انتزاع ذخیره‌سازی فایل.
///
/// <para>
/// ⚠️ Application/API هرگز مسیر فیزیکی نمی‌شناسند؛ فقط کلید ذخیره‌سازی.
/// همین انتزاع اجازه می‌دهد بعداً S3/MinIO جای دیسک محلی بنشیند بدون تغییر
/// UseCaseها (ADR-017).
/// </para>
/// </summary>
public interface IFileStorage
{
    /// <summary>ذخیرهٔ محتوا و بازگرداندن کلید + حجم واقعی نوشته‌شده.</summary>
    Task<StoredFile> SaveAsync(Stream content, string? originalName, string? contentType,
        CancellationToken cancellationToken = default);

    /// <summary>باز کردن محتوا برای خواندن؛ نبودِ فایل → <c>NotFoundException</c> در UseCase.</summary>
    Task<Stream?> OpenReadAsync(string storageKey, CancellationToken cancellationToken = default);

    /// <summary>حذف محتوا — اگر نبود، بی‌صدا موفق است (idempotent).</summary>
    Task DeleteAsync(string storageKey, CancellationToken cancellationToken = default);
}
