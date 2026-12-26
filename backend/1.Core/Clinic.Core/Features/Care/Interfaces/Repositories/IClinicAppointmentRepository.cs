using Clinic.Core.Features.Care.Entities;

namespace Clinic.Core.Features.Care.Interfaces.Repositories;

public interface IClinicAppointmentRepository
{
    Task<ClinicAppointment?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>نوبت‌های یک بازهٔ زمانی؛ فیلتر پزشک اختیاری است.</summary>
    Task<IReadOnlyList<ClinicAppointment>> ListAsync(Guid? doctorId, DateTime? fromUtc, DateTime? toUtc,
        CancellationToken cancellationToken = default);

    /// <summary>آیا پزشک در این بازه نوبتِ زمان‌گیر دارد؟ (بررسی تداخل)</summary>
    Task<bool> HasConflictAsync(Guid doctorId, DateTime startAtUtc, DateTime endAtUtc,
        Guid? ignoreAppointmentId = null, CancellationToken cancellationToken = default);

    /// <summary>تعداد نوبت‌های فعال با همین زمان شروع (برای کنترل ظرفیت اسلات).</summary>
    Task<int> CountActiveAtStartAsync(Guid doctorId, DateTime startAtUtc,
        Guid? ignoreAppointmentId = null, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ClinicAppointment>> ListByPatientAsync(Guid patientId,
        CancellationToken cancellationToken = default);

    /// <summary>نوبت‌های آنلاینِ در انتظار پرداخت که مهلتشان گذشته است.</summary>
    Task<IReadOnlyList<ClinicAppointment>> ListExpiredAsync(DateTime nowUtc,
        CancellationToken cancellationToken = default);

    Task AddAsync(ClinicAppointment appointment, CancellationToken cancellationToken = default);
}
