using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>برنامهٔ حضور هفتگی یک پزشک.</summary>
public sealed class GetDoctorScheduleUseCase
{
    private readonly IDoctorRepository _doctors;
    private readonly ICurrentUser _currentUser;

    public GetDoctorScheduleUseCase(IDoctorRepository doctors, ICurrentUser currentUser)
    {
        _doctors = doctors;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<ScheduleSlotDto>> ExecuteAsync(Guid doctorId,
        CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.CareRead);

        _ = await _doctors.GetByIdAsync(doctorId, cancellationToken)
            ?? throw new NotFoundException("پزشک پیدا نشد.");

        var schedules = await _doctors.ListSchedulesAsync(doctorId, cancellationToken);

        return schedules.Select(CareMapper.ToDto).ToList();
    }
}
