using Clinic.Core.Common.Security;
using Clinic.Core.Features.Auth.Interfaces.Repositories;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Core.Features.Files.Interfaces.Repositories;
using Clinic.Core.Interfaces.Repositories;
using Clinic.Core.Interfaces.Services;
using Clinic.Infrastructure.Common.Repositories;
using Clinic.Infrastructure.Common.Services;
using Clinic.Infrastructure.Features.Auth.Options;
using Clinic.Infrastructure.Features.Auth.Services;
using Clinic.Infrastructure.Features.Files.Options;
using Clinic.Infrastructure.Features.Files.Services;
using Clinic.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Clinic.Infrastructure.DependencyInjection;

/// <summary>ثبت وابستگی‌های لایهٔ Infrastructure.</summary>
public static class InfrastructureServiceRegistration
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? configuration["DB_CONNECTION"];

        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException(
                "رشتهٔ اتصال تنظیم نشده است. آن را در appsettings.Development.json یا متغیر "
                + "محیطی ConnectionStrings__DefaultConnection قرار دهید.");

        var commandTimeoutSeconds = configuration.GetValue("Database:CommandTimeoutSeconds", 30);

        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(connectionString, sql =>
            {
                sql.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName);

                if (commandTimeoutSeconds > 0)
                    sql.CommandTimeout(commandTimeoutSeconds);
            }));

        // ---------- تنظیمات ----------
        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .Validate(options => !string.IsNullOrWhiteSpace(options.Key),
                "Jwt:Key تنظیم نشده است.")
            .Validate(options => options.Key.Length >= 32,
                "Jwt:Key باید حداقل ۳۲ کاراکتر باشد.")
            .Validate(options => options.AccessTokenExpiryMinutes is > 0 and <= 120,
                "Jwt:AccessTokenExpiryMinutes باید بین ۱ تا ۱۲۰ باشد.")
            .ValidateOnStart();

        services.AddSingleton(TimeProvider.System);

        /* کش کوتاه‌مدت بررسی SecurityStamp — SecurityStampValidator از آن می‌خواهد. */
        services.AddMemoryCache(options => options.SizeLimit = 256);

        // ---------- ذخیره‌سازی فایل (ADR-017) ----------
        services.AddOptions<StorageOptions>()
            .Bind(configuration.GetSection(StorageOptions.SectionName))
            .Validate(options => !string.IsNullOrWhiteSpace(options.RootPath),
                "Storage:RootPath تنظیم نشده است.")
            .ValidateOnStart();

        // ---------- مخازن و واحد کار ----------
        services.AddScoped<IPatientRepository, PatientRepository>();
        services.AddScoped<IDoctorRepository, DoctorRepository>();
        services.AddScoped<IClinicServiceRepository, ClinicServiceRepository>();
        services.AddScoped<IClinicAppointmentRepository, ClinicAppointmentRepository>();
        services.AddScoped<IEncounterRepository, EncounterRepository>();
        services.AddScoped<IPrescriptionRepository, PrescriptionRepository>();
        services.AddScoped<IQueueRepository, QueueRepository>();
        services.AddScoped<IInvoiceRepository, InvoiceRepository>();
        services.AddScoped<IPaymentRepository, PaymentRepository>();
        services.AddScoped<IExpenseRepository, ExpenseRepository>();
        services.AddScoped<ISmsLogRepository, SmsLogRepository>();
    services.AddScoped<IClinicalRecordRepository, ClinicalRecordRepository>();
    services.AddScoped<IReportRepository, ReportRepository>();
    services.AddScoped<ISpecialtyRepository, SpecialtyRepository>();
        services.AddScoped<IClinicSpecialtyRepository, ClinicSpecialtyRepository>();
        services.AddScoped<IWaitlistRepository, WaitlistRepository>();
        services.AddScoped<IInventoryRepository, InventoryRepository>();
        services.AddScoped<IDrugInteractionRepository, DrugInteractionRepository>();
        services.AddScoped<IMediaFileRepository, MediaFileRepository>();
        services.AddScoped<IOtpCodeRepository, OtpCodeRepository>();
        services.AddScoped<ISensitiveChangeRequestRepository, SensitiveChangeRequestRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IAuditLogRepository, AuditLogRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddScoped<ISecurityStampValidator, SecurityStampValidator>();

        // ---------- سرویس‌ها ----------
        services.AddSingleton<IOtpSettings, OtpSettings>();
        services.AddSingleton<IClinicScheduling, ClinicScheduling>();
        services.AddSingleton<ISmsSender, MelipayamakSmsSender>();
        services.AddSingleton<IConsultEstimator, LlmConsultEstimator>();
        services.AddScoped<IFileStorage, LocalFileStorage>();
        services.AddScoped<ITokenService, JwtTokenService>();
        services.AddScoped<IPasswordHasher, BcryptPasswordHasher>();
        services.AddScoped<IAuditLogService, AuditLogService>();
        services.AddScoped<DbInitializer>();

        // ---------- سرویس‌های زمان‌بندی‌شده ----------
        services.AddHostedService<AppointmentExpiryService>();
        services.AddHostedService<AppointmentReminderService>();

        return services;
    }
}
