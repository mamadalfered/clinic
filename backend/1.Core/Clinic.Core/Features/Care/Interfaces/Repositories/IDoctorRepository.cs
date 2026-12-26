using Clinic.Core.Features.Care.Entities;

namespace Clinic.Core.Features.Care.Interfaces.Repositories;

public interface IDoctorRepository
{
    Task<Doctor?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Doctor?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>یافتن پزشک با شمارهٔ تماس (برای لینک خودکار حساب کاربری تأییدشده به رکورد پزشک).</summary>
    Task<Doctor?> GetByMobileAsync(string mobile, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Doctor>> ListAsync(string? specialty, bool onlyActive,
        CancellationToken cancellationToken = default);

    /// <summary>تعداد پزشکان متصل به یک کلید تخصص (برای جلوگیری از حذف تخصص در حال استفاده).</summary>
    Task<int> CountBySpecialtyAsync(string key, CancellationToken cancellationToken = default);

    Task AddAsync(Doctor doctor, CancellationToken cancellationToken = default);

    /// <summary>بازه‌های حضور هفتگی یک پزشک، مرتب بر اساس روز و ساعت شروع.</summary>
    Task<IReadOnlyList<DoctorSchedule>> ListSchedulesAsync(Guid doctorId,
        CancellationToken cancellationToken = default);

    /// <summary>حذف همهٔ بازه‌های حضور یک پزشک برای جایگزینی کامل برنامهٔ هفتگی.</summary>
    Task RemoveSchedulesAsync(Guid doctorId, CancellationToken cancellationToken = default);

    Task AddSchedulesAsync(IEnumerable<DoctorSchedule> schedules,
        CancellationToken cancellationToken = default);

    /// <summary>استثنای برنامهٔ حضور در یک بازهٔ UTC (برای روز مشخص).</summary>
    Task<IReadOnlyList<ScheduleException>> ListExceptionsAsync(Guid doctorId, DateTime fromUtc,
        DateTime toUtc, CancellationToken cancellationToken = default);

    Task AddExceptionAsync(ScheduleException exception, CancellationToken cancellationToken = default);

    Task<ScheduleException?> GetExceptionAsync(Guid id, CancellationToken cancellationToken = default);
    Task RemoveExceptionAsync(ScheduleException exception, CancellationToken cancellationToken = default);
}
