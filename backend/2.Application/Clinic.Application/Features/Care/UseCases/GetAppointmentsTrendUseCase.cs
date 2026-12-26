using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Features.Care.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>روند روزانهٔ نوبت‌ها (کل/انجام‌شده/لغو-غیبت) در بازهٔ زمانی.</summary>
public sealed class GetAppointmentsTrendUseCase
{
    private readonly IReportRepository _reports;
    private readonly ICurrentUser _currentUser;

    public GetAppointmentsTrendUseCase(IReportRepository reports, ICurrentUser currentUser)
    {
        _reports = reports;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<AppointmentPointDto>> ExecuteAsync(DateTime? fromUtc, DateTime? toUtc,
        CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.CareRead);
        var (from, to) = GetDashboardUseCase.ResolveRange(fromUtc, toUtc);

        var points = await _reports.AppointmentsByDayAsync(from, to, cancellationToken);
        return points
            .Select(point => new AppointmentPointDto
            {
                Day = point.Day,
                Total = point.Total,
                Completed = point.Completed,
                Cancelled = point.Cancelled,
            })
            .ToList();
    }
}
