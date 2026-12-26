using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Common.Repositories;

/// <summary>ریپازیتوری نوبت کلینیک — بدون SaveChanges.</summary>
public sealed class ClinicAppointmentRepository : IClinicAppointmentRepository
{
    private readonly AppDbContext _context;

    public ClinicAppointmentRepository(AppDbContext context) => _context = context;

    public Task<ClinicAppointment?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _context.ClinicAppointments.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

    public async Task<IReadOnlyList<ClinicAppointment>> ListAsync(Guid? doctorId, DateTime? fromUtc,
        DateTime? toUtc, CancellationToken cancellationToken = default)
    {
        var query = _context.ClinicAppointments.AsNoTracking();

        if (doctorId is { } id && id != Guid.Empty)
            query = query.Where(item => item.DoctorId == id);

        if (fromUtc is { } from)
            query = query.Where(item => item.StartAtUtc >= from);

        if (toUtc is { } to)
            query = query.Where(item => item.StartAtUtc < to);

        return await query
            .OrderBy(item => item.StartAtUtc)
            .ToListAsync(cancellationToken);
    }

    public Task<bool> HasConflictAsync(Guid doctorId, DateTime startAtUtc, DateTime endAtUtc,
        Guid? ignoreAppointmentId = null, CancellationToken cancellationToken = default) =>
        _context.ClinicAppointments.AnyAsync(item =>
            item.DoctorId == doctorId &&
            (ignoreAppointmentId == null || item.Id != ignoreAppointmentId) &&
            ClinicAppointmentStatuses.Blocking.Contains(item.Status) &&
            item.StartAtUtc < endAtUtc &&
            item.EndAtUtc > startAtUtc, cancellationToken);

    public async Task<IReadOnlyList<ClinicAppointment>> ListByPatientAsync(Guid patientId,
        CancellationToken cancellationToken = default) =>
        await _context.ClinicAppointments.AsNoTracking()
            .Where(item => item.PatientId == patientId)
            .OrderByDescending(item => item.StartAtUtc)
            .ToListAsync(cancellationToken);

    public Task<int> CountActiveAtStartAsync(Guid doctorId, DateTime startAtUtc,
        Guid? ignoreAppointmentId = null, CancellationToken cancellationToken = default) =>
        _context.ClinicAppointments.CountAsync(item =>
            item.DoctorId == doctorId &&
            item.StartAtUtc == startAtUtc &&
            (ignoreAppointmentId == null || item.Id != ignoreAppointmentId) &&
            ClinicAppointmentStatuses.Blocking.Contains(item.Status), cancellationToken);

    public async Task<IReadOnlyList<ClinicAppointment>> ListExpiredAsync(DateTime nowUtc,
        CancellationToken cancellationToken = default) =>
        await _context.ClinicAppointments
            .Where(item => item.Status == ClinicAppointmentStatuses.PendingPayment &&
                           item.ExpiresAt != null && item.ExpiresAt < nowUtc)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(ClinicAppointment appointment,
        CancellationToken cancellationToken = default) =>
        await _context.ClinicAppointments.AddAsync(appointment, cancellationToken);
}
