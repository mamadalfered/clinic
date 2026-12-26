using System.Globalization;
using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Core.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>ثبت استثنای برنامهٔ حضور (مرخصی/تعطیلی/شیفت اضافه) برای یک پزشک.</summary>
public sealed class AddScheduleExceptionUseCase
{
    private readonly IDoctorRepository _doctors;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public AddScheduleExceptionUseCase(IDoctorRepository doctors, IUnitOfWork unitOfWork, ICurrentUser currentUser)
    {
        _doctors = doctors;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task<ScheduleExceptionDto> ExecuteAsync(Guid doctorId, ScheduleExceptionRequest request,
        CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.CareWrite);
        _ = await _doctors.GetByIdAsync(doctorId, cancellationToken)
            ?? throw new NotFoundException("پزشک پیدا نشد.");

        if (!DateTime.TryParseExact(request.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var date))
            throw new AppValidationException("تاریخ باید به شکل YYYY-MM-DD باشد.");

        var exception = ScheduleException.Create(doctorId, DateTime.SpecifyKind(date.Date, DateTimeKind.Utc),
            request.Type, ParseTime(request.StartTime), ParseTime(request.EndTime), request.SlotMinutes,
            request.Reason, DateTime.UtcNow);

        await _doctors.AddExceptionAsync(exception, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return CareMapper.ToDto(exception);
    }

    private static TimeOnly? ParseTime(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        if (TimeOnly.TryParseExact(value, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
            return time;
        throw new AppValidationException("ساعت باید به شکل HH:mm باشد.");
    }
}
