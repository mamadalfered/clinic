using Clinic.API.Hubs;
using Clinic.Core.Interfaces.Services;
using Microsoft.AspNetCore.SignalR;

namespace Clinic.API.Common;

/// <summary>
/// پیاده‌سازی <see cref="IQueueNotifier"/> روی SignalR. سیگنال تغییر صف را به گروه یک پزشک می‌فرستد.
/// ارسال fail-safe است: هر خطا فقط لاگ می‌شود و جریان اصلی (ثبت/تغییر نوبت) را نمی‌شکند.
/// </summary>
public sealed class QueueNotifier : IQueueNotifier
{
    private readonly IHubContext<QueueHub> _hub;
    private readonly ILogger<QueueNotifier> _logger;

    public QueueNotifier(IHubContext<QueueHub> hub, ILogger<QueueNotifier> logger)
    {
        _hub = hub;
        _logger = logger;
    }

    public async Task QueueChangedAsync(Guid doctorId, string reason, CancellationToken cancellationToken = default)
    {
        try
        {
            await _hub.Clients
                .Group($"queue:{doctorId:N}")
                .SendAsync(QueueHub.QueueChangedEvent, new { doctorId, reason }, cancellationToken);
        }
        catch (Exception ex)
        {
            // صف همچنان با polling به‌روز می‌شود؛ پس شکست realtime نباید عملیات را باطل کند.
            _logger.LogWarning(ex, "ارسال سیگنال تغییر صف برای پزشک {DoctorId} ناموفق بود.", doctorId);
        }
    }
}
