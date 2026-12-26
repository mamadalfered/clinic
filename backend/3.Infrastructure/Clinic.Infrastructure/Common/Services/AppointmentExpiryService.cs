using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Core.Interfaces.Repositories;
using Clinic.Core.Interfaces.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Clinic.Infrastructure.Common.Services;

/// <summary>
/// آزادسازی نوبت‌های آنلاینِ در انتظار پرداخت که مهلت holdشان گذشته است.
///
/// <para>
/// hold بدون Redis: نوبت با وضعیت <c>pendingPayment</c> + <c>ExpiresAt</c> ثبت
/// می‌شود؛ این سرویس هر چند ثانیه آن‌ها را لغو می‌کند تا زمان پزشک آزاد شود.
/// چون مخزن/UnitOfWork scoped هستند، هر دور یک scope ساخته می‌شود.
/// </para>
/// </summary>
public sealed class AppointmentExpiryService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<AppointmentExpiryService> _logger;
    private readonly int _intervalSeconds;

    public AppointmentExpiryService(IServiceScopeFactory scopeFactory,
        ILogger<AppointmentExpiryService> logger, IConfiguration configuration)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        var seconds = configuration.GetValue("Clinic:ExpiryScanSeconds", 60);
        _intervalSeconds = seconds < 15 ? 15 : seconds;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(_intervalSeconds));

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (await timer.WaitForNextTickAsync(stoppingToken))
                    await ReleaseExpiredAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "آزادسازی نوبت‌های منقضی ناموفق بود؛ دور بعدی ادامه می‌دهد.");
            }
        }
    }

    private async Task ReleaseExpiredAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var appointments = scope.ServiceProvider.GetRequiredService<IClinicAppointmentRepository>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var notifier = scope.ServiceProvider.GetRequiredService<IQueueNotifier>();
        var now = DateTime.UtcNow;

        var expired = await appointments.ListExpiredAsync(now, cancellationToken);
        if (expired.Count == 0)
            return;

        foreach (var appointment in expired)
            appointment.Expire(now);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        // اطلاع زنده: اسلات‌های آزادشده را به بینندگان آن پزشک خبر بده.
        foreach (var doctorId in expired.Select(a => a.DoctorId).Distinct())
            await notifier.QueueChangedAsync(doctorId, "appointment", cancellationToken);

        _logger.LogInformation("{Count} نوبت منقضی آزاد شد.", expired.Count);
    }
}
