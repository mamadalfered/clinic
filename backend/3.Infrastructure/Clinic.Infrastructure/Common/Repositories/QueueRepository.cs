using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Common.Repositories;

/// <summary>ریپازیتوری صف پذیرش — بدون SaveChanges.</summary>
public sealed class QueueRepository : IQueueRepository
{
    private readonly AppDbContext _context;
    public QueueRepository(AppDbContext context) => _context = context;

    public Task<QueueTicket?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _context.QueueTickets.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

    public async Task<IReadOnlyList<QueueTicket>> ListByDoctorDateAsync(Guid doctorId, DateTime fromUtc,
        DateTime toUtc, CancellationToken cancellationToken = default) =>
        await _context.QueueTickets.AsNoTracking()
            .Where(t => t.DoctorId == doctorId && t.ServiceDate >= fromUtc && t.ServiceDate < toUtc)
            .OrderBy(t => t.QueueNumber)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(QueueTicket ticket, CancellationToken cancellationToken = default) =>
        await _context.QueueTickets.AddAsync(ticket, cancellationToken);

    public async Task AddEventAsync(QueueEvent ticketEvent, CancellationToken cancellationToken = default) =>
        await _context.QueueEvents.AddAsync(ticketEvent, cancellationToken);
}
