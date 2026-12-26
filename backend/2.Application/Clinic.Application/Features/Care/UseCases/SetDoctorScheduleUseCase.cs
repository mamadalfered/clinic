using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Core.Interfaces.Repositories;
using System.Globalization;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>
/// جایگزینی کامل برنامهٔ هفتگی پزشک — فهرست ارسالی جای قبلی را می‌گیرد.
///
/// <para>
/// ⚠️ «جایگزینی» عمدی است: با ویرایش تکی، ردیف جامانده یعنی حضور اشتباهِ یک
/// روز. نوبت‌های ثبت‌شده دست‌نخورده می‌مانند؛ فقط نوبت آزادِ ساخته‌شده از این
/// برنامه تغییر می‌کند.
/// </para>
/// </summary>
public sealed class SetDoctorScheduleUseCase
{
    private readonly IDoctorRepository _doctors;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public SetDoctorScheduleUseCase(IDoctorRepository doctors, IUnitOfWork unitOfWork,
        ICurrentUser currentUser)
    {
        _doctors = doctors;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<ScheduleSlotDto>> ExecuteAsync(Guid doctorId,
        SetScheduleRequest request, CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.CareWrite);

        _ = await _doctors.GetByIdAsync(doctorId, cancellationToken)
            ?? throw new NotFoundException("پزشک پیدا نشد.");

        var now = DateTime.UtcNow;

        var slots = request.Slots.Select(slot => DoctorSchedule.Create(doctorId, slot.DayOfWeek,
            ParseTime(slot.StartTime), ParseTime(slot.EndTime), slot.SlotMinutes, now,
            slot.CapacityPerSlot, slot.IsPublished, ParseDate(slot.ValidFrom), ParseDate(slot.ValidTo))).ToList();

        /* ⚠️ تداخل بازه‌های یک روز باید رد شود؛ وگرنه یک ساعت دو بار پیشنهاد
           می‌شود و بیمار دو نوبت هم‌زمان می‌گیرد. */
        foreach (var group in slots.GroupBy(slot => slot.DayOfWeek))
        {
            var ordered = group.OrderBy(slot => slot.StartTime).ToList();
            for (var index = 1; index < ordered.Count; index++)
            {
                if (ordered[index].StartTime < ordered[index - 1].EndTime)
                    throw new AppValidationException(
                        $"بازه‌های روز {CareWeekdays.Names[group.Key]} با هم تداخل دارند.");
            }
        }

        await _doctors.RemoveSchedulesAsync(doctorId, cancellationToken);
        await _doctors.AddSchedulesAsync(slots, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return slots
            .OrderBy(slot => slot.DayOfWeek)
            .ThenBy(slot => slot.StartTime)
            .Select(CareMapper.ToDto)
            .ToList();
    }

    private static TimeOnly ParseTime(string? value)
    {
        if (TimeOnly.TryParseExact(value, "HH:mm", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var time))
            return time;

        throw new AppValidationException("ساعت باید به شکل HH:mm باشد (مثال: 09:30).");
    }

    private static DateOnly? ParseDate(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        if (DateTime.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var date))
            return DateOnly.FromDateTime(date);
        throw new AppValidationException("تاریخ باید به شکل YYYY-MM-DD باشد.");
    }
}
