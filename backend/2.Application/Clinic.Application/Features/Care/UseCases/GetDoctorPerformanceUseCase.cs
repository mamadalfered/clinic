using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Features.Care.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>عملکرد پزشکان (تعداد نوبت، انجام‌شده، نیامده، درآمد) در بازه.</summary>
public sealed class GetDoctorPerformanceUseCase
{
    private readonly IReportRepository _reports;
    private readonly ICurrentUser _currentUser;

    public GetDoctorPerformanceUseCase(IReportRepository reports, ICurrentUser currentUser)
    {
        _reports = reports;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<DoctorPerformanceDto>> ExecuteAsync(DateTime? fromUtc, DateTime? toUtc,
        CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.ReportsRead);
        var (from, to) = GetDashboardUseCase.ResolveRange(fromUtc, toUtc);

        var rows = await _reports.DoctorPerformanceAsync(from, to, cancellationToken);
        return rows
            .Select(row => new DoctorPerformanceDto
            {
                DoctorId = row.DoctorId,
                DoctorName = row.DoctorName,
                Appointments = row.Appointments,
                Completed = row.Completed,
                NoShow = row.NoShow,
                Revenue = row.Revenue,
            })
            .ToList();
    }
}
