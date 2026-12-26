using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Common.Repositories;

public sealed class InvoiceRepository : IInvoiceRepository
{
    private readonly AppDbContext _context;
    public InvoiceRepository(AppDbContext context) => _context = context;

    public Task<Invoice?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _context.Invoices.Include(i => i.Items).FirstOrDefaultAsync(i => i.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Invoice>> ListByPatientAsync(Guid patientId, CancellationToken cancellationToken = default) =>
        await _context.Invoices.AsNoTracking().Include(i => i.Items)
            .Where(i => i.PatientId == patientId)
            .OrderByDescending(i => i.IssuedAt)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Invoice>> ListByDateRangeAsync(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default) =>
        await _context.Invoices.AsNoTracking().Include(i => i.Items)
            .Where(i => i.IssuedAt >= fromUtc && i.IssuedAt < toUtc)
            .OrderByDescending(i => i.IssuedAt)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(Invoice invoice, CancellationToken cancellationToken = default) =>
        await _context.Invoices.AddAsync(invoice, cancellationToken);
}

public sealed class PaymentRepository : IPaymentRepository
{
    private readonly AppDbContext _context;
    public PaymentRepository(AppDbContext context) => _context = context;

    public Task<Payment?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _context.Payments.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public Task<Payment?> GetByAuthorityAsync(string authority, CancellationToken cancellationToken = default) =>
        _context.Payments.FirstOrDefaultAsync(p => p.GatewayAuthority == authority, cancellationToken);

    public async Task<IReadOnlyList<Payment>> ListByPatientAsync(Guid patientId, CancellationToken cancellationToken = default) =>
        await _context.Payments.AsNoTracking()
            .Where(p => p.PatientId == patientId)
            .OrderByDescending(p => p.PaidAt)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(Payment payment, CancellationToken cancellationToken = default) =>
        await _context.Payments.AddAsync(payment, cancellationToken);
}

public sealed class ExpenseRepository : IExpenseRepository
{
    private readonly AppDbContext _context;
    public ExpenseRepository(AppDbContext context) => _context = context;

    public async Task<IReadOnlyList<Expense>> ListAsync(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default) =>
        await _context.Expenses.AsNoTracking()
            .Where(e => e.SpentAt >= fromUtc && e.SpentAt < toUtc)
            .OrderByDescending(e => e.SpentAt)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(Expense expense, CancellationToken cancellationToken = default) =>
        await _context.Expenses.AddAsync(expense, cancellationToken);
}
