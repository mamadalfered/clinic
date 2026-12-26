using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Features.Care.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>آخرین پیامک‌های ارسالی (ردیابی یادآوری/تأیید).</summary>
public sealed class ListSmsLogsUseCase
{
    private readonly ISmsLogRepository _smsLogs;
    private readonly ICurrentUser _currentUser;

    public ListSmsLogsUseCase(ISmsLogRepository smsLogs, ICurrentUser currentUser)
    {
        _smsLogs = smsLogs;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<SmsLogDto>> ExecuteAsync(int take = 100, CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.CareRead);
        var logs = await _smsLogs.ListRecentAsync(take is < 1 or > 500 ? 100 : take, cancellationToken);
        return logs.Select(CareMapper.ToDto).ToList();
    }
}
