using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Common.Repositories;

/// <summary>مخزن لیست انتظار با join نام بیمار/پزشک.</summary>
public sealed class WaitlistRepository : IWaitlistRepository
{
    private readonly AppDbContext _context;

    public WaitlistRepository(AppDbContext context) => _context = context;

    public async Task AddAsync(WaitlistEntry entry, CancellationToken cancellationToken = default) =>
        await _context.WaitlistEntries.AddAsync(entry, cancellationToken);

    public async Task<WaitlistEntry?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await _context.WaitlistEntries.FirstOrDefaultAsync(entry => entry.Id == id, cancellationToken);

    public async Task<IReadOnlyList<WaitlistView>> ListAsync(Guid? doctorId, bool onlyActive,
        CancellationToken cancellationToken = default)
    {
        var query = _context.WaitlistEntries.AsNoTracking();
        if (doctorId is { } did) query = query.Where(entry => entry.DoctorId == did);
        if (onlyActive) query = query.Where(entry => entry.Status == WaitlistStatuses.Waiting || entry.Status == WaitlistStatuses.Notified);

        return await (
            from entry in query
            join patient in _context.Patients.AsNoTracking() on entry.PatientId equals patient.Id
            join doctor in _context.Doctors.AsNoTracking() on entry.DoctorId equals doctor.Id
            orderby entry.PreferredDateUtc descending
            select new WaitlistView(
                entry.Id, entry.PatientId, patient.FullName, entry.DoctorId, doctor.FullName,
                entry.PreferredDateUtc, entry.Status, entry.Note, entry.CreatedAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> ExistsActiveAsync(Guid patientId, Guid doctorId, DateTime preferredDateUtc,
        CancellationToken cancellationToken = default) =>
        await _context.WaitlistEntries.AnyAsync(entry =>
            entry.PatientId == patientId
            && entry.DoctorId == doctorId
            && entry.PreferredDateUtc == preferredDateUtc.Date
            && (entry.Status == WaitlistStatuses.Waiting || entry.Status == WaitlistStatuses.Notified),
            cancellationToken);
}
