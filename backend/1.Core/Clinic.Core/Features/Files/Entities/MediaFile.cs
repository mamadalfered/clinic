using Clinic.Core.Common;
using Clinic.Core.Common.Localization;
using Clinic.Core.Exceptions;

namespace Clinic.Core.Features.Files.Entities;

/// <summary>گونهٔ فایل — از Content-Type استنتاج می‌شود، نه از پسوند نام.</summary>
public enum MediaKind
{
    Image = 0,
    Video = 1,
    Document = 2,
}

/// <summary>
/// سطح دسترسی فایل.
/// <para>
/// <c>Public</c> یعنی هر کسی با لینک می‌تواند ببیند (لوگو، عکس محصول، بنر).
/// <c>Private</c> یعنی فقط مالک/دارندهٔ <c>files.manage</c> — برای مدارک و
/// پیوست‌های حساس.
/// </para>
/// </summary>
public enum MediaVisibility
{
    Public = 0,
    Private = 1,
}

/// <summary>
/// فایل آپلودشده — فراداده در دیتابیس، محتوا در <c>IFileStorage</c>.
///
/// <para>
/// ⚠️ نام اصلی فایل هرگز مسیر ذخیره‌سازی نمی‌شود: نام کاربری می‌تواند شامل
/// <c>../</c> یا کاراکترهای کنترلی باشد (Path Traversal). کلید ذخیره‌سازی
/// ساختهٔ سرور و مستقل از ورودی است.
/// </para>
/// </summary>
public sealed class MediaFile : BaseEntity
{
    public const int OriginalNameMaxLength = 255;
    public const long MaxImageBytes = 8L * 1024 * 1024;
    public const long MaxVideoBytes = 120L * 1024 * 1024;
    public const long MaxDocumentBytes = 25L * 1024 * 1024;

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid OwnerId { get; private set; }
    public MediaKind Kind { get; private set; }
    public MediaVisibility Visibility { get; private set; }
    public string OriginalName { get; private set; } = string.Empty;
    public string StorageKey { get; private set; } = string.Empty;
    public string ContentType { get; private set; } = string.Empty;
    public long SizeBytes { get; private set; }

    public bool IsDeleted { get; private set; }
    public DateTime? DeletedAt { get; private set; }

    private MediaFile() { } // EF

    /// <summary>
    /// ساخت فرادادهٔ فایل. محتوا پیش‌تر در Storage ذخیره شده و حجم واقعی
    /// نوشته‌شده در <paramref name="sizeBytes"/> آمده است.
    /// </summary>
    public static MediaFile Create(Guid ownerId, string? originalName, string? contentType,
        long sizeBytes, string? storageKey, MediaVisibility visibility, DateTime nowUtc)
    {
        if (ownerId == Guid.Empty)
            throw new AppValidationException(UserMessages.Get("file.validation.ownerInvalid"));

        var name = originalName?.Trim();
        if (string.IsNullOrWhiteSpace(name))
            throw new AppValidationException(UserMessages.Get("file.validation.nameRequired"));
        if (name.Length > OriginalNameMaxLength)
            throw new AppValidationException(UserMessages.Get("file.validation.nameLength",
                OriginalNameMaxLength));

        var key = storageKey?.Trim();
        if (string.IsNullOrWhiteSpace(key))
            throw new AppValidationException(UserMessages.Get("file.validation.storageKeyInvalid"));

        var kind = KindFromContentType(contentType);
        var maxBytes = MaxBytesFor(kind);

        if (sizeBytes <= 0)
            throw new AppValidationException(UserMessages.Get("file.validation.sizeInvalid"));
        if (sizeBytes > maxBytes)
            throw new AppValidationException(UserMessages.Get("file.validation.sizeTooLarge",
                maxBytes / (1024 * 1024)));

        return new MediaFile
        {
            OwnerId = ownerId,
            Kind = kind,
            Visibility = visibility,
            OriginalName = name,
            StorageKey = key,
            ContentType = NormalizeContentType(contentType),
            SizeBytes = sizeBytes,
            CreatedAt = nowUtc,
        };
    }

    /// <summary>حذف نرم — محتوا در Storage جداگانه (و پس از ثبت) پاک می‌شود.</summary>
    public void SoftDelete(DateTime nowUtc)
    {
        if (IsDeleted) return;

        IsDeleted = true;
        DeletedAt = nowUtc;
        UpdatedAt = nowUtc;
    }

    public bool IsOwnedBy(Guid userId) => userId != Guid.Empty && OwnerId == userId;

    public bool IsPublic => Visibility == MediaVisibility.Public;

    /// <summary>سقف حجم بر اساس گونهٔ فایل — در Validator هم استفاده می‌شود.</summary>
    public static long MaxBytesFor(MediaKind kind) => kind switch
    {
        MediaKind.Image => MaxImageBytes,
        MediaKind.Video => MaxVideoBytes,
        _ => MaxDocumentBytes,
    };

    public static bool IsAllowedContentType(string? contentType) =>
        AllowedContentTypes.ContainsKey(NormalizeContentType(contentType));

    /// <summary>
    /// استنتاج گونه از Content-Type. پسوند نام ملاک نیست: کاربر می‌تواند
    /// <c>report.pdf.exe</c> بفرستد با Content-Type درست یا غلط.
    /// </summary>
    public static MediaKind KindFromContentType(string? contentType)
    {
        var normalized = NormalizeContentType(contentType);
        if (!AllowedContentTypes.TryGetValue(normalized, out var kind))
            throw new AppValidationException(UserMessages.Get("file.validation.typeNotAllowed"));
        return kind;
    }

    public static string NormalizeContentType(string? contentType) =>
        (contentType ?? string.Empty).Split(';')[0].Trim().ToLowerInvariant();

    private static readonly IReadOnlyDictionary<string, MediaKind> AllowedContentTypes =
        new Dictionary<string, MediaKind>(StringComparer.OrdinalIgnoreCase)
        {
            ["image/jpeg"] = MediaKind.Image,
            ["image/png"] = MediaKind.Image,
            ["image/webp"] = MediaKind.Image,
            ["image/gif"] = MediaKind.Image,
            ["video/mp4"] = MediaKind.Video,
            ["video/webm"] = MediaKind.Video,
            ["application/pdf"] = MediaKind.Document,
            ["application/msword"] = MediaKind.Document,
            ["application/vnd.openxmlformats-officedocument.wordprocessingml.document"] =
                MediaKind.Document,
            ["application/vnd.ms-excel"] = MediaKind.Document,
            ["application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"] =
                MediaKind.Document,
        };
}
