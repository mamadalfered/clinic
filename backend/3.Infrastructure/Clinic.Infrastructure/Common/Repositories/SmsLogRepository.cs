using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Common.Repositories;

public sealed class SmsLogRepository : ISmsLogRepository
{
    private readonly AppDbContext _context;
    public SmsLogRepository(AppDbContext context) => _context = context;

    public async Task AddAsync(SmsLog log, CancellationToken cancellationToken = default) =>
        await _context.SmsLogs.AddAsync(log, cancellationToken);

    public async Task<IReadOnlyList<string>> KindsForAppointmentAsync(Guid appointmentId, CancellationToken cancellationToken = default) =>
        await _context.SmsLogs.AsNoTracking()
            .Where(l => l.AppointmentId == appointmentId)
            .Select(l => l.Kind)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<SmsLog>> ListRecentAsync(int take, CancellationToken cancellationToken = default) =>
        await _context.SmsLogs.AsNoTracking()
            .OrderByDescending(l => l.CreatedAt)
            .Take(take)
            .ToListAsync(cancellationToken);
}
