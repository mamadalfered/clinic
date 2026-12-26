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
/// یادآوری پیامکی نوبت‌ها: هر چند دقیقه، نوبت‌های قطعیِ ۲۴ ساعت آینده که هنوز
/// پیامک یادآوری (۲۴س/۲س) برایشان نرفته را پیدا و ارسال می‌کند. تصمیم «کدام
/// نوبت و چه نوعی» در <see cref="ReminderPolicy"/> (خالص، قابل‌تست) است.
/// </summary>
public sealed class AppointmentReminderService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<AppointmentReminderService> _logger;
    private readonly int _intervalSeconds;

    public AppointmentReminderService(IServiceScopeFactory scopeFactory,
        ILogger<AppointmentReminderService> logger, IConfiguration configuration)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        var seconds = configuration.GetValue("Sms:ReminderScanSeconds", 300);
        _intervalSeconds = seconds < 30 ? 30 : seconds;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // یک دقیقه پس از بالا آمدن، سپس هر دوره.
        await Task.Delay(TimeSpan.FromSeconds(60), stoppingToken).ContinueWith(_ => { }, CancellationToken.None);
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(_intervalSeconds));
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (await timer.WaitForNextTickAsync(stoppingToken))
                    await ScanAsync(stoppingToken);
            }
            catch (OperationCanceledException) { break; }
            catch (Exception exception)
            {
                _logger.LogError(exception, "اسکن یادآوری پیامکی ناموفق بود.");
            }
        }
    }

    private async Task ScanAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var provider = scope.ServiceProvider;
        var appointments = provider.GetRequiredService<IClinicAppointmentRepository>();
        var patients = provider.GetRequiredService<IPatientRepository>();
        var doctors = provider.GetRequiredService<IDoctorRepository>();
        var smsLogs = provider.GetRequiredService<ISmsLogRepository>();
        var sender = provider.GetRequiredService<ISmsSender>();
        var unitOfWork = provider.GetRequiredService<IUnitOfWork>();

        var now = DateTime.UtcNow;
        var upcoming = await appointments.ListAsync(null, now, now.AddDays(1), cancellationToken);

        foreach (var appointment in upcoming)
        {
            var sent = await smsLogs.KindsForAppointmentAsync(appointment.Id, cancellationToken);
            var kind = ReminderPolicy.NeedsReminder(appointment, now, sent);
            if (kind is null) continue;

            var patient = await patients.GetByIdAsync(appointment.PatientId, cancellationToken);
            if (patient is null) continue;

            var doctor = await doctors.GetByIdAsync(appointment.DoctorId, cancellationToken);
            var when = appointment.StartAtUtc.ToString("yyyy/MM/dd HH:mm");
            var lead = kind == SmsKinds.Reminder2 ? "دو ساعت" : "یک روز";
            var body = $"یادآوری نوبت {lead} قبل — " +
                       $"{doctor?.FullName ?? "پزشک"}، ساعت {when}.";

            var providerId = await sender.SendAsync(patient.Mobile, body, cancellationToken);
            var status = providerId is not null ? SmsLogStatuses.Sent : SmsLogStatuses.Logged;

            await smsLogs.AddAsync(SmsLog.Create(patient.Mobile, body, kind, status, providerId,
                appointment.Id, now), cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}
