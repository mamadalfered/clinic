using Clinic.Application.Features.Files.DTOs;
using Clinic.Core.Features.Files.Entities;

namespace Clinic.Application.Features.Files;

/// <summary>نگاشت فایل — کلیدهای رشته‌ای برای API، مسیر عمومی برای URL.</summary>
public static class FileMapper
{
    public const string PublicBasePath = "/api/files";

    public static MediaFileDto ToDto(MediaFile file) => new()
    {
        Id = file.Id,
        Kind = KindKey(file.Kind),
        Visibility = file.Visibility == MediaVisibility.Private ? "private" : "public",
        OriginalName = file.OriginalName,
        ContentType = file.ContentType,
        SizeBytes = file.SizeBytes,
        Url = $"{PublicBasePath}/{file.Id}",
        CreatedAt = file.CreatedAt,
    };

    public static string KindKey(MediaKind kind) => kind switch
    {
        MediaKind.Image => "image",
        MediaKind.Video => "video",
        _ => "document",
    };
}
