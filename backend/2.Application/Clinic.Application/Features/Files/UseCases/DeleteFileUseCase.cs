using Clinic.Application.Common.Helpers;
using Clinic.Core.Common;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Files.Entities;
using Clinic.Core.Features.Files.Interfaces.Repositories;
using Clinic.Core.Interfaces.Repositories;
using Clinic.Core.Interfaces.Services;
using Microsoft.Extensions.Logging;

namespace Clinic.Application.Features.Files.UseCases;

/// <summary>
/// حذف نرم فایل — <c>DELETE /api/files/{id}</c>.
///
/// <para>
/// ⚠️ محتوای دیسک هم حذف می‌شود، ولی ترتیب درست این است: اول رکورد (نرم) و
/// بعد فایل. اگر حذف دیسک شکست بخورد، رکورد حذف‌شده است و ابزار پاک‌سازی
/// دوره‌ای می‌تواند بعداً فایل یتیم را جمع کند؛ عکس این ترتیب یعنی محتوای
/// رکوردِ زنده ناپدید می‌شود که بازیابی‌ناپذیر است.
/// </para>
/// </summary>
public sealed class DeleteFileUseCase
{
    private readonly IMediaFileRepository _files;
    private readonly IFileStorage _storage;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditLogService _auditLog;
    private readonly ILogger<DeleteFileUseCase> _logger;

    public DeleteFileUseCase(IMediaFileRepository files, IFileStorage storage,
        IUnitOfWork unitOfWork, IAuditLogService auditLog, ILogger<DeleteFileUseCase> logger)
    {
        _files = files;
        _storage = storage;
        _unitOfWork = unitOfWork;
        _auditLog = auditLog;
        _logger = logger;
    }

    public async Task ExecuteAsync(Guid id, Guid requesterId, bool canManageAll,
        string? ipAddress, string? userAgent, CancellationToken cancellationToken = default)
    {
        var file = await _files.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(ApiResponseHelper.Localize("file.notFound"));

        if (!canManageAll && !file.IsOwnedBy(requesterId))
            throw new ForbiddenException(ApiResponseHelper.Localize("file.deleteForbidden"));

        file.SoftDelete(DateTime.UtcNow);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        try
        {
            await _storage.DeleteAsync(file.StorageKey, cancellationToken);
        }
        catch (Exception storageError)
        {
            _logger.LogWarning(storageError,
                "حذف محتوای فایل {StorageKey} ناموفق بود؛ رکورد حذف شده است.", file.StorageKey);
        }

        await _auditLog.LogAsync(requesterId, AuditActions.FileDeleted, nameof(MediaFile),
            file.Id.ToString(), $"حذف فایل «{file.OriginalName}».", ipAddress, userAgent,
            cancellationToken);
    }
}
