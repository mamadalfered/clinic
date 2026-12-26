using System.Data.Common;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Clinic.Infrastructure.Persistence;

namespace Clinic.Tests.Integration;

/// <summary>شمارندهٔ دستورهای SELECT — برای گارد رگرسیون N+1.</summary>
public sealed class SqlStatementCounter : DbCommandInterceptor
{
    private int _count;

    public int Count => Volatile.Read(ref _count);

    public void Reset() => Interlocked.Exchange(ref _count, 0);

    public override InterceptionResult<DbDataReader> ReaderExecuting(DbCommand command,
        CommandEventData eventData, InterceptionResult<DbDataReader> result)
    {
        Track(command);
        return base.ReaderExecuting(command, eventData, result);
    }

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command, CommandEventData eventData,
        InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
    {
        Track(command);
        return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
    }

    public override InterceptionResult<object> ScalarExecuting(DbCommand command,
        CommandEventData eventData, InterceptionResult<object> result)
    {
        Track(command);
        return base.ScalarExecuting(command, eventData, result);
    }

    public override ValueTask<InterceptionResult<object>> ScalarExecutingAsync(DbCommand command,
        CommandEventData eventData, InterceptionResult<object> result,
        CancellationToken cancellationToken = default)
    {
        Track(command);
        return base.ScalarExecutingAsync(command, eventData, result, cancellationToken);
    }

    private void Track(DbCommand command)
    {
        if (command.CommandText.TrimStart().StartsWith("SELECT", StringComparison.OrdinalIgnoreCase))
            Interlocked.Increment(ref _count);
    }
}

/// <summary>
/// هاست تست روی SQL Server LocalDB.
///
/// <para>
/// ⚠️ چرا SQLite نه: داشبورد ادمین روی ستون <c>decimal</c> عمل <c>SUM</c>
/// دارد و EF Core SQLite این را پشتیبانی نمی‌کند؛ با LocalDB همان SQL
/// تولید می‌شود که در بهره‌برداری اجرا می‌شود. اگر LocalDB نصب نباشد،
/// تست‌های این کلاس Skip می‌شوند (نه Fail) — <see cref="LocalDbFactAttribute"/>.
/// </para>
/// </summary>
public sealed class SqlServerApiFactory : ApiTestFactory
{
    private readonly string _databaseName = "ClinicTests_" + Guid.NewGuid().ToString("N");

    public SqlStatementCounter Counter { get; } = new();

    public string ConnectionString =>
        $@"Server=(localdb)\MSSQLLocalDB;Database={_databaseName};" +
        "Integrated Security=True;TrustServerCertificate=True;Connect Timeout=30";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<AppDbContext>();

            services.AddDbContext<AppDbContext>(options => options
                .UseSqlServer(ConnectionString)
                .AddInterceptors(Counter));
        });
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            try
            {
                using var scope = Services.CreateScope();
                scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureDeleted();
            }
            catch
            {
                // پاک‌سازی تست نباید نتیجه را تغییر دهد.
            }
        }

        base.Dispose(disposing);
    }
}

/// <summary>تست فقط روی ماشینی اجرا می‌شود که SQL Server LocalDB دارد.</summary>
public sealed class LocalDbFactAttribute : FactAttribute
{
    public LocalDbFactAttribute()
    {
        if (!LocalDb.IsAvailable)
            Skip = "SQL Server LocalDB در این ماشین نصب نیست.";
    }
}

public static class LocalDb
{
    public static bool IsAvailable { get; } = Detect();

    private static bool Detect()
    {
        try
        {
            var candidates = new[]
            {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                    "Microsoft SQL Server", "150", "Tools", "Binn", "SqlLocalDB.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                    "Microsoft SQL Server", "160", "Tools", "Binn", "SqlLocalDB.exe"),
            };

            if (!candidates.Any(File.Exists)) return false;

            using var process = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(
                candidates.First(File.Exists), "info MSSQLLocalDB")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            });

            if (process is null) return false;

            process.WaitForExit(5000);
            return process.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }
}