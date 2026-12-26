using Clinic.Core.Features.Care.Entities;

namespace Clinic.Core.Features.Care.Interfaces.Repositories;

/// <summary>کوئری‌های تجمیعی فقط‌خواندنی برای گزارش و داشبورد مدیریتی.</summary>
public interface IReportRepository
{
    Task<IReadOnlyList<StatusCount>> AppointmentStatusCountsAsync(DateTime fromUtc, DateTime toUtc,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RevenuePoint>> RevenueByDayAsync(DateTime fromUtc, DateTime toUtc,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AppointmentDayPoint>> AppointmentsByDayAsync(DateTime fromUtc, DateTime toUtc,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DoctorPerformance>> DoctorPerformanceAsync(DateTime fromUtc, DateTime toUtc,
        CancellationToken cancellationToken = default);

    Task<decimal> TotalPaidAsync(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default);

    Task<decimal> TotalExpensesAsync(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default);

    Task<int> CountPatientsAsync(DateTime? upToUtc, CancellationToken cancellationToken = default);
}
