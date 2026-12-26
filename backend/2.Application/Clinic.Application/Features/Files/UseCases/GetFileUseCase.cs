using Clinic.Application.Common.Helpers;
using Clinic.Application.Features.Files.DTOs;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Files.Entities;
using Clinic.Core.Features.Files.Interfaces.Repositories;
using Clinic.Core.Interfaces.Services;

namespace Clinic.Application.Features.Files.UseCases;

/// <summary>محتوا + فرادادهٔ فایل برای پاسخ دانلود.</summary>
public sealed record FileContent(MediaFileDto File, Stream Content);

/// <summary>
/// دریافت فایل — <c>GET /api/files/{id}</c>.
///
/// <para>
/// ⚠️ قاعدهٔ دسترسی دو لایه است:
/// </para>
/// <list type="number">
/// <item>فایل <c>Public</c> (لوگو، عکس محصول، بنر) با لینک برای همه قابل
/// مشاهده است — چون <c>&lt;img src&gt;</c> نمی‌تواند هدر Authorization بفرستد.</item>
/// <item>فایل <c>Private</c> فقط برای مالک یا دارندهٔ <c>files.manage</c>.
/// مالکیت در همین UseCase بررسی می‌شود، نه در Controller.</item>
/// </list>
/// </summary>
public sealed class GetFileUseCase
{
    private readonly IMediaFileRepository _files;
    private readonly IFileStorage _storage;

    public GetFileUseCase(IMediaFileRepository files, IFileStorage storage)
    {
        _files = files;
        _storage = storage;
    }

    public async Task<FileContent> ExecuteAsync(Guid id, Guid? requesterId, bool canManageAll,
        CancellationToken cancellationToken = default)
    {
        var file = await _files.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(ApiResponseHelper.Localize("file.notFound"));

        if (!file.IsPublic && !canManageAll && !file.IsOwnedBy(requesterId ?? Guid.Empty))
        {
            /* ۴۰۳ برای کاربر ناشناس هم درست است: وجود فایل لو نمی‌رود. */
            throw new ForbiddenException(ApiResponseHelper.Localize("file.forbidden"));
        }

        var content = await _storage.OpenReadAsync(file.StorageKey, cancellationToken)
            ?? throw new NotFoundException(ApiResponseHelper.Localize("file.contentMissing"));

        return new FileContent(FileMapper.ToDto(file), content);
    }
}
