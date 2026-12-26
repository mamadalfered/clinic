using Clinic.Core.Features.Files.Entities;
using Clinic.Core.Interfaces.Services;
using Clinic.Infrastructure.Features.Files.Options;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Clinic.Infrastructure.Features.Files.Services;

/// <summary>
/// ذخیره‌سازی فایل روی دیسک محلی — پیاده‌سازی توسعه/تک‌سرور (ADR-017).
///
/// <para>
/// ⚠️ امنیت مسیر: کلید ذخیره‌سازی را خود این کلاس می‌سازد، ولی باز هم قبل از
/// هر نوشتن/خواندن مسیر نهایی با ریشه مقایسه می‌شود. علت: اگر روزی کلید از
/// دیتابیس/ورودی بیاید، یک <c>../</c> می‌تواند بیرون از ریشه بنویسد
/// (Path Traversal). این گارد ارزان است و همیشه می‌ماند.
/// </para>
///
/// <para>
/// ⚠️ نام فایل اصلی ذخیره نمی‌شود؛ فقط پسوندِ استنتاج‌شده از Content-Type.
/// نام اصلی در دیتابیس (MediaFile.OriginalName) نگه داشته می‌شود و هنگام
/// دانلود به‌عنوان نام پیشنهادی برمی‌گردد.
/// </para>
/// </summary>
public sealed class LocalFileStorage : IFileStorage
{
    private readonly string _rootPath;
    private readonly ILogger<LocalFileStorage> _logger;

    public LocalFileStorage(IOptions<StorageOptions> options, IHostEnvironment environment,
        ILogger<LocalFileStorage> logger)
    {
        _logger = logger;

        var configured = options.Value.RootPath;

        _rootPath = Path.GetFullPath(Path.IsPathRooted(configured)
            ? configured
            : Path.Combine(environment.ContentRootPath, configured));
    }

    public async Task<StoredFile> SaveAsync(Stream content, string? originalName,
        string? contentType, CancellationToken cancellationToken = default)
    {
        var extension = ExtensionFor(contentType);
        var storageKey = $"{DateTime.UtcNow:yyyy/MM}/{Guid.NewGuid():N}{extension}";
        var fullPath = ResolvePath(storageKey);

        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);

        /* ⚠️ FileMode.CreateNew: اگر کلید تصادفاً موجود باشد، بازنویسی نمی‌کنیم
           (بازنویسی یعنی از دست رفتن فایل کاربر دیگر). */
        await using (var output = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write,
                         FileShare.None, 81920, useAsync: true))
        {
            await content.CopyToAsync(output, cancellationToken);
            await output.FlushAsync(cancellationToken);
        }

        var sizeBytes = new FileInfo(fullPath).Length;

        _logger.LogInformation("فایل {StorageKey} ذخیره شد ({SizeBytes} بایت).",
            storageKey, sizeBytes);

        return new StoredFile(storageKey, sizeBytes);
    }

    public Task<Stream?> OpenReadAsync(string storageKey,
        CancellationToken cancellationToken = default)
    {
        var fullPath = ResolvePath(storageKey);

        if (!File.Exists(fullPath)) return Task.FromResult<Stream?>(null);

        Stream stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read,
            FileShare.Read, 81920, useAsync: true);

        return Task.FromResult<Stream?>(stream);
    }

    public Task DeleteAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        var fullPath = ResolvePath(storageKey);

        // idempotent: نبودِ فایل خطا نیست.
        if (File.Exists(fullPath)) File.Delete(fullPath);

        return Task.CompletedTask;
    }

    private string ResolvePath(string storageKey)
    {
        var normalizedKey = (storageKey ?? string.Empty).Replace('\\', '/').TrimStart('/');
        var fullPath = Path.GetFullPath(Path.Combine(_rootPath, normalizedKey));

        var rootWithSeparator = _rootPath.EndsWith(Path.DirectorySeparatorChar)
            ? _rootPath
            : _rootPath + Path.DirectorySeparatorChar;

        if (!fullPath.StartsWith(rootWithSeparator, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("کلید ذخیره‌سازی خارج از ریشهٔ مجاز است.");

        return fullPath;
    }

    /// <summary>پسوند از Content-Type — نه از نام فایل (نام قابل جعل است).</summary>
    private static string ExtensionFor(string? contentType) =>
        MediaFile.NormalizeContentType(contentType) switch
        {
            "image/jpeg" => ".jpg",
            "image/png" => ".png",
            "image/webp" => ".webp",
            "image/gif" => ".gif",
            "video/mp4" => ".mp4",
            "video/webm" => ".webm",
            "application/pdf" => ".pdf",
            "application/msword" => ".doc",
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document" => ".docx",
            "application/vnd.ms-excel" => ".xls",
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet" => ".xlsx",
            _ => string.Empty,
        };
}
