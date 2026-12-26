using Clinic.Core.Common.Entities;
using Clinic.Core.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Common.Repositories;

public sealed class AuditLogRepository : IAuditLogRepository
{
    private readonly Persistence.AppDbContext _context;

    public AuditLogRepository(Persistence.AppDbContext context) => _context = context;

    public async Task AddAsync(AuditLog log, CancellationToken cancellationToken = default) =>
        await _context.AuditLogs.AddAsync(log, cancellationToken);

    public async Task<(IReadOnlyList<AuditLog> Items, int TotalCount)> ListAsync(
        AuditLogQuery query, CancellationToken cancellationToken = default)
    {
        var source = _context.AuditLogs.AsNoTracking().AsQueryable();

        if (query.UserId.HasValue)
            source = source.Where(log => log.UserId == query.UserId.Value);

        if (!string.IsNullOrWhiteSpace(query.Action))
            source = source.Where(log => log.Action == query.Action);

        if (query.FromUtc.HasValue)
            source = source.Where(log => log.CreatedAt >= query.FromUtc.Value);

        if (query.ToUtc.HasValue)
            source = source.Where(log => log.CreatedAt <= query.ToUtc.Value);

        var totalCount = await source.CountAsync(cancellationToken);

        var items = await source
            .OrderByDescending(log => log.CreatedAt)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }
}
