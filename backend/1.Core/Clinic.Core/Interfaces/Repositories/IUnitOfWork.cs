namespace Clinic.Core.Interfaces.Repositories;

/// <summary>
/// واحد کار — تنها مسیر ذخیره‌سازی و مدیریت تراکنش.
///
/// <para>
/// قاعدهٔ سخت: هیچ Repositoryی حق ندارد <c>SaveChangesAsync</c> صدا بزند.
/// فقط UseCase با <see cref="SaveChangesAsync"/> یک واحد اتمی می‌سازد و در
/// صورت نیاز تراکنش را دور چند عملیات می‌پیچد.
/// </para>
/// </summary>
public interface IUnitOfWork : IDisposable
{
    bool HasActiveTransaction { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    Task BeginTransactionAsync(CancellationToken cancellationToken = default);

    Task CommitTransactionAsync(CancellationToken cancellationToken = default);

    Task RollbackTransactionAsync(CancellationToken cancellationToken = default);
}
