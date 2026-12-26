using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Features.Care.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>داشبورد مدیریتی: شمارش نوبت‌ها، درآمد/هزینه/سود و تعداد بیماران.</summary>
public sealed class GetDashboardUseCase
{
    private readonly IReportRepository _reports;
    private readonly ICurrentUser _currentUser;

    public GetDashboardUseCase(IReportRepository reports, ICurrentUser currentUser)
    {
        _reports = reports;
        _currentUser = currentUser;
    }

    public async Task<DashboardDto> ExecuteAsync(DateTime? fromUtc, DateTime? toUtc,
        CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.ReportsRead);
        var (from, to) = ResolveRange(fromUtc, toUtc);

        var statusCounts = await _reports.AppointmentStatusCountsAsync(from, to, cancellationToken);
        var revenue = await _reports.TotalPaidAsync(from, to, cancellationToken);
        var expenses = await _reports.TotalExpensesAsync(from, to, cancellationToken);
        var patients = await _reports.CountPatientsAsync(to, cancellationToken);

        int Count(string status) => statusCounts.FirstOrDefault(item => item.Status == status)?.Count ?? 0;

        return new DashboardDto
        {
            FromUtc = from,
            ToUtc = to,
            TotalAppointments = statusCounts.Sum(item => item.Count),
            Completed = Count(ClinicAppointmentStatuses.Completed),
            NoShow = Count(ClinicAppointmentStatuses.NoShow),
            Cancelled = Count(ClinicAppointmentStatuses.Cancelled),
            ByStatus = statusCounts.Select(item => new StatusCountDto { Status = item.Status, Count = item.Count }).ToList(),
            Revenue = revenue,
            Expenses = expenses,
            Net = revenue - expenses,
            Patients = patients,
        };
    }

    internal static (DateTime From, DateTime To) ResolveRange(DateTime? fromUtc, DateTime? toUtc)
    {
        var to = (toUtc ?? DateTime.UtcNow).ToUniversalTime();
        var from = (fromUtc ?? to.AddDays(-30)).ToUniversalTime();
        if (from >= to) from = to.AddDays(-1);
        return (from, to);
    }
}
