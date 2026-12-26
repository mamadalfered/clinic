using Clinic.Application.Common.Helpers;
using Clinic.Application.Features.Files.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Files.Entities;
using Clinic.Core.Features.Files.Interfaces.Repositories;
using Clinic.Core.Interfaces.Repositories;
using Clinic.Core.Interfaces.Services;
using Microsoft.Extensions.Logging;

namespace Clinic.Application.Features.Files.UseCases;

/// <summary>
/// آپلود فایل — <c>POST /api/files</c>.
///
/// <para>
/// ⚠️ ترتیب کار مهم است: اعتبارسنجی «شکل» (نوع/حجم) قبل از نوشتن روی دیسک
/// انجام می‌شود؛ وگرنه فایل ۲ گیگابایتی ردشده هم دیسک را پر می‌کند. اعتبارسنجی
/// نهایی (حجم واقعی نوشته‌شده) بعد از ذخیره در دامنه انجام می‌شود، چون فقط
/// Storage می‌داند چه مقدار واقعاً نوشته شد.
/// </para>
///
/// <para>
/// ⚠️ اگر ذخیره در دیتابیس شکست بخورد، فایل یتیم می‌ماند. برای همین در
/// <c>catch</c> فایل Storage حذف می‌شود؛ حذفِ ناموفق فقط لاگ می‌شود تا خطای
/// اصلی پنهان نشود (پاک‌سازی دوره‌ای فایل‌های یتیم کار جداگانه است).
/// </para>
/// </summary>
public sealed class UploadFileUseCase
{
    private readonly IMediaFileRepository _files;
    private readonly IFileStorage _storage;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditLogService _auditLog;
    private readonly ILogger<UploadFileUseCase> _logger;

    public UploadFileUseCase(IMediaFileRepository files, IFileStorage storage,
        IUnitOfWork unitOfWork, IAuditLogService auditLog, ILogger<UploadFileUseCase> logger)
    {
        _files = files;
        _storage = storage;
        _unitOfWork = unitOfWork;
        _auditLog = auditLog;
        _logger = logger;
    }

    public async Task<MediaFileDto> ExecuteAsync(UploadFileRequest request, Guid ownerId,
        string? ipAddress, string? userAgent, CancellationToken cancellationToken = default)
    {
        if (request.Content is null)
            throw new AppValidationException(ApiResponseHelper.Localize("file.uploadMissing"));

        // اعتبارسنجی زودهنگام گونهٔ فایل — پیش از نوشتن روی دیسک.
        _ = MediaFile.KindFromContentType(request.ContentType);

        StoredFile? stored = null;

        try
        {
            stored = await _storage.SaveAsync(request.Content, request.FileName,
                request.ContentType, cancellationToken);

            var file = MediaFile.Create(ownerId, request.FileName, request.ContentType,
                stored.SizeBytes, stored.StorageKey, request.Visibility, DateTime.UtcNow);

            await _files.AddAsync(file, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("File {FileId} ({Kind}, {Size} bytes) uploaded by {OwnerId}.",
                file.Id, file.Kind, file.SizeBytes, ownerId);

            await _auditLog.LogAsync(ownerId, AuditActions.FileUploaded, nameof(MediaFile),
                file.Id.ToString(), $"آپلود فایل «{file.OriginalName}» ({file.SizeBytes:N0} بایت).",
                ipAddress, userAgent, cancellationToken);

            return FileMapper.ToDto(file);
        }
        catch
        {
            if (stored is not null)
            {
                try
                {
                    await _storage.DeleteAsync(stored.StorageKey, CancellationToken.None);
                }
                catch (Exception cleanupError)
                {
                    _logger.LogWarning(cleanupError,
                        "حذف فایل یتیم {StorageKey} پس از شکست آپلود ناموفق بود.", stored.StorageKey);
                }
            }

            throw;
        }
    }
}
