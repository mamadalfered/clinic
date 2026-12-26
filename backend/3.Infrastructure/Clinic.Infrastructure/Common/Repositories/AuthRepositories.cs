using Clinic.Core.Features.Auth.Entities;
using Clinic.Core.Features.Auth.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Common.Repositories;

/// <summary>
/// مخزن کدهای یک‌بارمصرف.
/// ⚠️ آخرین کد بر اساس <c>CreatedAt</c> انتخاب می‌شود؛ کدهای قدیمی‌تر باقی
/// می‌مانند (برای حسابرسی) ولی قابل استفاده نیستند چون Verify فقط آخرین را
/// می‌خواند.
/// </summary>
public sealed class OtpCodeRepository : IOtpCodeRepository
{
    private readonly Persistence.AppDbContext _context;

    public OtpCodeRepository(Persistence.AppDbContext context) => _context = context;

    public Task<OtpCode?> GetLatestAsync(string mobile, string purpose,
        CancellationToken cancellationToken = default) =>
        _context.OtpCodes
            .Where(code => code.Mobile == mobile && code.Purpose == purpose)
            .OrderByDescending(code => code.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task AddAsync(OtpCode code, CancellationToken cancellationToken = default) =>
        await _context.OtpCodes.AddAsync(code, cancellationToken);
}

/// <summary>مخزن درخواست‌های تغییر حساس.</summary>
public sealed class SensitiveChangeRequestRepository : ISensitiveChangeRequestRepository
{
    private readonly Persistence.AppDbContext _context;

    public SensitiveChangeRequestRepository(Persistence.AppDbContext context) => _context = context;

    public Task<SensitiveChangeRequest?> GetByIdAsync(Guid id,
        CancellationToken cancellationToken = default) =>
        _context.SensitiveChangeRequests.FirstOrDefaultAsync(request => request.Id == id,
            cancellationToken);

    public async Task<IReadOnlyList<SensitiveChangeRequest>> ListByOwnerAsync(Guid ownerId,
        CancellationToken cancellationToken = default) =>
        await _context.SensitiveChangeRequests
            .AsNoTracking()
            .Where(request => request.OwnerId == ownerId)
            .OrderByDescending(request => request.CreatedAt)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(SensitiveChangeRequest request,
        CancellationToken cancellationToken = default) =>
        await _context.SensitiveChangeRequests.AddAsync(request, cancellationToken);
}
