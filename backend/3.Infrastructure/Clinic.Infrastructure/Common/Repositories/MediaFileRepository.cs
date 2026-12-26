using Clinic.Core.Features.Files.Entities;
using Clinic.Core.Features.Files.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Common.Repositories;

/// <summary>مخزن فرادادهٔ فایل — بدون SaveChanges (قاعدهٔ واحد کار).</summary>
public sealed class MediaFileRepository : IMediaFileRepository
{
    private readonly Persistence.AppDbContext _context;

    public MediaFileRepository(Persistence.AppDbContext context) => _context = context;

    public Task<MediaFile?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _context.MediaFiles.FirstOrDefaultAsync(file => file.Id == id, cancellationToken);

    public async Task AddAsync(MediaFile file, CancellationToken cancellationToken = default) =>
        await _context.MediaFiles.AddAsync(file, cancellationToken);
}
