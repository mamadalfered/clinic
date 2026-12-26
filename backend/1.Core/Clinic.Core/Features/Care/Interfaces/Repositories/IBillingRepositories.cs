using Clinic.Core.Features.Care.Entities;

namespace Clinic.Core.Features.Care.Interfaces.Repositories;

public interface IInvoiceRepository
{
    Task<Invoice?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Invoice>> ListByPatientAsync(Guid patientId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Invoice>> ListByDateRangeAsync(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default);
    Task AddAsync(Invoice invoice, CancellationToken cancellationToken = default);
}

public interface IPaymentRepository
{
    Task<Payment?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Payment?> GetByAuthorityAsync(string authority, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Payment>> ListByPatientAsync(Guid patientId, CancellationToken cancellationToken = default);
    Task AddAsync(Payment payment, CancellationToken cancellationToken = default);
}

public interface IExpenseRepository
{
    Task<IReadOnlyList<Expense>> ListAsync(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default);
    Task AddAsync(Expense expense, CancellationToken cancellationToken = default);
}
