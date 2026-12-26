using Clinic.Core.Common.Entities;
using Clinic.Core.Interfaces.Repositories;
using Clinic.Core.Interfaces.Services;
using Microsoft.Extensions.Logging;

namespace Clinic.Infrastructure.Common.Services;

/// <summary>
/// ثبت حسابرسی — «بهترین تلاش» (best-effort).
///
/// <para>
/// ⚠️⚠️ اگر ثبت لاگ شکست بخورد، عملیات اصلی <b>نباید</b> شکست بخورد.
/// استثنا این‌جا بلعیده و لاگ می‌شود؛ چون از دست رفتن یک ردیف حسابرسی
/// بهتر از از دست رفتن ویرایش کاربر است. (اگر سیاست سازمانی «حسابرسی
/// اجباری» است، برعکسش کن و تراکنش را با هم ببند.)
/// </para>
/// </summary>
public sealed class AuditLogService : IAuditLogService
{
    private const int MaxDetailsLength = 2000;
    private const int MaxUserAgentLength = 512;

    private readonly IAuditLogRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<AuditLogService> _logger;

    public AuditLogService(IAuditLogRepository repository, IUnitOfWork unitOfWork,
        ILogger<AuditLogService> logger)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task LogAsync(Guid? userId, string action, string entityType, string? entityId,
        string details, string? ipAddress = null, string? userAgent = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var log = new AuditLog
            {
                UserId = userId,
                Action = Truncate(action, 100) ?? "Unknown",
                EntityType = Truncate(entityType, 100) ?? "Unknown",
                EntityId = Truncate(entityId, 100),
                Details = Truncate(details, MaxDetailsLength) ?? string.Empty,
                IpAddress = Truncate(ipAddress, 64),
                UserAgent = Truncate(userAgent, MaxUserAgentLength),
            };

            await _repository.AddAsync(log, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception,
                "ثبت حسابرسی شکست خورد. Action={Action} Entity={EntityType}/{EntityId}",
                action, entityType, entityId);
        }
    }

    private static string? Truncate(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var trimmed = value.Trim();
        return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength];
    }
}
