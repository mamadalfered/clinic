using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Clinic.Infrastructure.Persistence;

/// <summary>
/// ساخت DbContext برای ابزار خط فرمان (<c>dotnet ef</c>).
///
/// <para>
/// ⚠️ چرا این کلاس لازم است: بدون آن، EF سعی می‌کند Host برنامه را بسازد و
/// Program.cs هم عمداً بدون <c>Jwt:Key</c> بالا نمی‌آید (تا سرّی در مخزن
/// نباشد). نتیجه: <c>dotnet ef migrations add</c> با خطای «کلید تنظیم نشده»
/// شکست می‌خورد. این کلاس مسیر ساخت Host را کامل دور می‌زند.
/// </para>
///
/// <para>
/// رشتهٔ اتصال از متغیر محیطی <c>ConnectionStrings__DefaultConnection</c>
/// خوانده می‌شود و در نبود آن از مقدار توسعهٔ پیش‌فرض استفاده می‌کند. این
/// رشته فقط برای <b>ساخت migration</b> است، نه اجرای برنامه.
/// </para>
/// </summary>
public sealed class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? Environment.GetEnvironmentVariable("DB_CONNECTION")
            ?? "Server=localhost;Database=ClinicDb;Integrated Security=True;TrustServerCertificate=True";

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(connectionString, sql =>
                sql.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName))
            .Options;

        return new AppDbContext(options);
    }
}
