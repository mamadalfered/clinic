using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Features.Care.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>روند درآمد روزانه در بازهٔ زمانی.</summary>
public sealed class GetRevenueTrendUseCase
{
    private readonly IReportRepository _reports;
    private readonly ICurrentUser _currentUser;

    public GetRevenueTrendUseCase(IReportRepository reports, ICurrentUser currentUser)
    {
        _reports = reports;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<RevenuePointDto>> ExecuteAsync(DateTime? fromUtc, DateTime? toUtc,
        CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.ReportsRead);
        var (from, to) = GetDashboardUseCase.ResolveRange(fromUtc, toUtc);

        var points = await _reports.RevenueByDayAsync(from, to, cancellationToken);
        return points
            .Select(point => new RevenuePointDto { Day = point.Day, Amount = point.Amount })
            .ToList();
    }
}
