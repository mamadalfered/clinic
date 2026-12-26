using System.Globalization;
using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Features.Care.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>فهرست استثناهای برنامهٔ یک پزشک در یک بازهٔ تاریخ (پیش‌فرض ۹۰ روز آینده).</summary>
public sealed class ListScheduleExceptionsUseCase
{
    private readonly IDoctorRepository _doctors;
    private readonly ICurrentUser _currentUser;

    public ListScheduleExceptionsUseCase(IDoctorRepository doctors, ICurrentUser currentUser)
    {
        _doctors = doctors;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<ScheduleExceptionDto>> ExecuteAsync(Guid doctorId, string? from,
        string? to, CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.CareRead);

        var start = ParseDate(from) ?? DateOnly.FromDateTime(DateTime.UtcNow.Date);
        var end = ParseDate(to) ?? start.AddDays(90);

        var exceptions = await _doctors.ListExceptionsAsync(doctorId,
            start.ToDateTime(new TimeOnly(0, 0)), end.ToDateTime(new TimeOnly(0, 0)).AddDays(1),
            cancellationToken);

        return exceptions.Select(CareMapper.ToDto).ToList();
    }

    private static DateOnly? ParseDate(string? value) =>
        DateTime.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var date) ? DateOnly.FromDateTime(date) : null;
}
