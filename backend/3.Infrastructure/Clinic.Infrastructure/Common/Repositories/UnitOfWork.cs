using Clinic.Core.Exceptions;
using Clinic.Core.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Clinic.Infrastructure.Common.Repositories;

/// <summary>
/// پیاده‌سازی واحد کار روی EF Core.
///
/// <para>
/// ⚠️ تنها جایی که <c>SaveChangesAsync</c> صدا زده می‌شود همین‌جاست (از
/// طریق UseCase). مخازن هرگز ذخیره نمی‌کنند.
/// </para>
///
/// <para>
/// ⚠️ <c>DbUpdateConcurrencyException</c> به <see cref="ConcurrencyException"/>
/// ترجمه می‌شود تا لایهٔ Application به EF Core وابسته نشود و API بتواند
/// آن را به ۴۰۹ نگاشت کند.
/// </para>
/// </summary>
public sealed class UnitOfWork : IUnitOfWork
{
    private readonly Persistence.AppDbContext _context;
    private readonly ILogger<UnitOfWork> _logger;
    private Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? _transaction;

    public UnitOfWork(Persistence.AppDbContext context, ILogger<UnitOfWork> logger)
    {
        _context = context;
        _logger = logger;
    }

    public bool HasActiveTransaction => _transaction is not null;

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            /* ⚠️ نام موجودیت‌های درگیر لاگ می‌شود؛ بدون آن، پیام ۴۰۹ کاربر
               هیچ سرنخی برای تشخیص نمی‌دهد و دیباگ به حدس تبدیل می‌شود. */
            _logger.LogWarning(exception,
                "Concurrency conflict on {Entities}.",
                string.Join(", ", exception.Entries.Select(entry => entry.Entity.GetType().Name)));

            throw new ConcurrencyException(
                "این رکورد هم‌زمان توسط کاربر دیگری تغییر کرده است. صفحه را بازخوانی کنید و دوباره تلاش کنید.",
                exception);
        }
    }

    public async Task BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction is not null)
            throw new InvalidOperationException("تراکنش فعال دیگری وجود دارد.");

        _transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
    }

    public async Task CommitTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction is null)
            throw new InvalidOperationException("تراکنش فعالی برای commit وجود ندارد.");

        await _transaction.CommitAsync(cancellationToken);
        await _transaction.DisposeAsync();
        _transaction = null;
    }

    public async Task RollbackTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction is null) return;

        await _transaction.RollbackAsync(cancellationToken);
        await _transaction.DisposeAsync();
        _transaction = null;
    }

    public void Dispose()
    {
        _transaction?.Dispose();
        _transaction = null;
    }
}
