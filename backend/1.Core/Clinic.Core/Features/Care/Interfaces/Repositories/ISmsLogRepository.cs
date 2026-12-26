using Clinic.Core.Features.Care.Entities;

namespace Clinic.Core.Features.Care.Interfaces.Repositories;

public interface ISmsLogRepository
{
    Task AddAsync(SmsLog log, CancellationToken cancellationToken = default);

    /// <summary>انواع پیامک‌های قبلاً‌ثبت‌شده برای یک نوبت (برای جلوگیری از تکرار یادآوری).</summary>
    Task<IReadOnlyList<string>> KindsForAppointmentAsync(Guid appointmentId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SmsLog>> ListRecentAsync(int take, CancellationToken cancellationToken = default);
}
