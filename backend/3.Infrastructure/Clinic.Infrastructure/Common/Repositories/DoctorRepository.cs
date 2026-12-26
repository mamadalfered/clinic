using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Common.Repositories;

/// <summary>ریپازیتوری پزشک و برنامهٔ حضور هفتگی — بدون SaveChanges.</summary>
public sealed class DoctorRepository : IDoctorRepository
{
    private readonly AppDbContext _context;

    public DoctorRepository(AppDbContext context) => _context = context;

    public Task<Doctor?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _context.Doctors.FirstOrDefaultAsync(doctor => doctor.Id == id, cancellationToken);

    public Task<Doctor?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default) =>
        _context.Doctors.FirstOrDefaultAsync(doctor => doctor.UserId == userId, cancellationToken);

    public Task<Doctor?> GetByMobileAsync(string mobile, CancellationToken cancellationToken = default) =>
        _context.Doctors.FirstOrDefaultAsync(doctor => doctor.Mobile == mobile, cancellationToken);

    public async Task<IReadOnlyList<Doctor>> ListAsync(string? specialty, bool onlyActive,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Doctors.AsNoTracking();

        if (onlyActive)
            query = query.Where(doctor => doctor.IsActive);

        if (!string.IsNullOrWhiteSpace(specialty))
            query = query.Where(doctor => doctor.Specialty == specialty);

        return await query
            .OrderBy(doctor => doctor.FullName)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Doctor doctor, CancellationToken cancellationToken = default) =>
        await _context.Doctors.AddAsync(doctor, cancellationToken);

    public Task<int> CountBySpecialtyAsync(string key, CancellationToken cancellationToken = default) =>
        _context.Doctors.CountAsync(doctor => doctor.Specialty == key, cancellationToken);

    public async Task<IReadOnlyList<DoctorSchedule>> ListSchedulesAsync(Guid doctorId,
        CancellationToken cancellationToken = default) =>
        await _context.DoctorSchedules.AsNoTracking()
            .Where(schedule => schedule.DoctorId == doctorId)
            .OrderBy(schedule => schedule.DayOfWeek)
            .ThenBy(schedule => schedule.StartTime)
            .ToListAsync(cancellationToken);

    public async Task RemoveSchedulesAsync(Guid doctorId, CancellationToken cancellationToken = default)
    {
        /* به‌جای ExecuteDelete تا با InMemory (تست‌های یکپارچه) هم کار کند؛
           تعداد بازه‌های یک پزشک کوچک است. SaveChanges در UnitOfWork انجام می‌شود. */
        var existing = await _context.DoctorSchedules
            .Where(schedule => schedule.DoctorId == doctorId)
            .ToListAsync(cancellationToken);

        if (existing.Count > 0)
            _context.DoctorSchedules.RemoveRange(existing);
    }

    public async Task AddSchedulesAsync(IEnumerable<DoctorSchedule> schedules,
        CancellationToken cancellationToken = default) =>
        await _context.DoctorSchedules.AddRangeAsync(schedules, cancellationToken);

    public async Task<IReadOnlyList<ScheduleException>> ListExceptionsAsync(Guid doctorId,
        DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default) =>
        await _context.ScheduleExceptions.AsNoTracking()
            .Where(e => e.DoctorId == doctorId && e.Date >= fromUtc && e.Date < toUtc)
            .OrderBy(e => e.Date)
            .ToListAsync(cancellationToken);

    public async Task AddExceptionAsync(ScheduleException exception, CancellationToken cancellationToken = default) =>
        await _context.ScheduleExceptions.AddAsync(exception, cancellationToken);

    public Task<ScheduleException?> GetExceptionAsync(Guid id, CancellationToken cancellationToken = default) =>
        _context.ScheduleExceptions.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    public Task RemoveExceptionAsync(ScheduleException exception, CancellationToken cancellationToken = default)
    {
        _context.ScheduleExceptions.Remove(exception);
        return Task.CompletedTask;
    }
}
