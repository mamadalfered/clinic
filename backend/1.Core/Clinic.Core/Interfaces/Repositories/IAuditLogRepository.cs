using Clinic.Core.Common.Entities;

namespace Clinic.Core.Interfaces.Repositories;

/// <summary>پارامترهای جست‌وجوی لاگ حسابرسی.</summary>
public sealed class AuditLogQuery
{
    public Guid? UserId { get; init; }
    public string? Action { get; init; }
    public DateTime? FromUtc { get; init; }
    public DateTime? ToUtc { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 50;
}

public interface IAuditLogRepository
{
    Task AddAsync(AuditLog log, CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<AuditLog> Items, int TotalCount)> ListAsync(AuditLogQuery query,
        CancellationToken cancellationToken = default);
}
