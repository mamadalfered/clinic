using Clinic.Core.Features.Files.Entities;

namespace Clinic.Core.Features.Files.Interfaces.Repositories;

/// <summary>مخزن فرادادهٔ فایل — بدون <c>SaveChanges</c>؛ ذخیره با <c>IUnitOfWork</c>.</summary>
public interface IMediaFileRepository
{
    Task<MediaFile?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task AddAsync(MediaFile file, CancellationToken cancellationToken = default);
}
