using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Common.Repositories;

/// <summary>کوئری‌های تجمیعی گزارش/داشبورد.</summary>
public sealed class ReportRepository : IReportRepository
{
    private readonly AppDbContext _context;

    public ReportRepository(AppDbContext context) => _context = context;

    public async Task<IReadOnlyList<StatusCount>> AppointmentStatusCountsAsync(DateTime fromUtc,
        DateTime toUtc, CancellationToken cancellationToken = default)
    {
        var grouped = await _context.ClinicAppointments.AsNoTracking()
            .Where(appointment => appointment.StartAtUtc >= fromUtc && appointment.StartAtUtc < toUtc)
            .GroupBy(appointment => appointment.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToListAsync(cancellationToken);

        return grouped
            .Select(item => new StatusCount(item.Status, item.Count))
            .ToList();
    }

    public async Task<IReadOnlyList<RevenuePoint>> RevenueByDayAsync(DateTime fromUtc, DateTime toUtc,
        CancellationToken cancellationToken = default)
    {
        var grouped = await _context.Payments.AsNoTracking()
            .Where(payment => payment.Status == PaymentStatuses.Paid
                              && payment.PaidAt >= fromUtc && payment.PaidAt < toUtc)
            .GroupBy(payment => payment.PaidAt.Date)
            .Select(group => new { Day = group.Key, Amount = group.Sum(payment => payment.Amount) })
            .OrderBy(item => item.Day)
            .ToListAsync(cancellationToken);

        return grouped
            .Select(item => new RevenuePoint(item.Day, item.Amount))
            .ToList();
    }

    public async Task<IReadOnlyList<AppointmentDayPoint>> AppointmentsByDayAsync(DateTime fromUtc, DateTime toUtc,
        CancellationToken cancellationToken = default)
    {
        var grouped = await _context.ClinicAppointments.AsNoTracking()
            .Where(appointment => appointment.StartAtUtc >= fromUtc && appointment.StartAtUtc < toUtc)
            .GroupBy(appointment => appointment.StartAtUtc.Date)
            .Select(group => new
            {
                Day = group.Key,
                Total = group.Count(),
                Completed = group.Count(a => a.Status == ClinicAppointmentStatuses.Completed),
                Cancelled = group.Count(a => a.Status == ClinicAppointmentStatuses.Cancelled
                                             || a.Status == ClinicAppointmentStatuses.NoShow),
            })
            .OrderBy(item => item.Day)
            .ToListAsync(cancellationToken);

        return grouped
            .Select(item => new AppointmentDayPoint(item.Day, item.Total, item.Completed, item.Cancelled))
            .ToList();
    }

    public async Task<IReadOnlyList<DoctorPerformance>> DoctorPerformanceAsync(DateTime fromUtc,
        DateTime toUtc, CancellationToken cancellationToken = default)
    {
        var rows = await _context.ClinicAppointments.AsNoTracking()
            .Where(appointment => appointment.StartAtUtc >= fromUtc && appointment.StartAtUtc < toUtc)
            .GroupBy(appointment => appointment.DoctorId)
            .Select(group => new
            {
                DoctorId = group.Key,
                Appointments = group.Count(),
                Completed = group.Count(a => a.Status == ClinicAppointmentStatuses.Completed),
                NoShow = group.Count(a => a.Status == ClinicAppointmentStatuses.NoShow),
                Revenue = group.Sum(a => a.PaidAmount),
            })
            .ToListAsync(cancellationToken);

        var doctorIds = rows.Select(row => row.DoctorId).ToList();
        var names = await _context.Doctors.AsNoTracking()
            .Where(doctor => doctorIds.Contains(doctor.Id))
            .ToDictionaryAsync(doctor => doctor.Id, doctor => doctor.FullName, cancellationToken);

        return rows
            .Select(row => new DoctorPerformance(row.DoctorId,
                names.TryGetValue(row.DoctorId, out var name) ? name : string.Empty,
                row.Appointments, row.Completed, row.NoShow, row.Revenue))
            .OrderByDescending(row => row.Appointments)
            .ToList();
    }

    public async Task<decimal> TotalPaidAsync(DateTime fromUtc, DateTime toUtc,
        CancellationToken cancellationToken = default) =>
        await _context.Payments.AsNoTracking()
            .Where(payment => payment.Status == PaymentStatuses.Paid
                              && payment.PaidAt >= fromUtc && payment.PaidAt < toUtc)
            .SumAsync(payment => payment.Amount, cancellationToken);

    public async Task<decimal> TotalExpensesAsync(DateTime fromUtc, DateTime toUtc,
        CancellationToken cancellationToken = default) =>
        await _context.Expenses.AsNoTracking()
            .Where(expense => expense.SpentAt >= fromUtc && expense.SpentAt < toUtc)
            .SumAsync(expense => expense.Amount, cancellationToken);

    public async Task<int> CountPatientsAsync(DateTime? upToUtc, CancellationToken cancellationToken = default)
    {
        var query = _context.Patients.AsNoTracking();
        if (upToUtc is { } to)
            query = query.Where(patient => patient.CreatedAt <= to);
        return await query.CountAsync(cancellationToken);
    }
}
