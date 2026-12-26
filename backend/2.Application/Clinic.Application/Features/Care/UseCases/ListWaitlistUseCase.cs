using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Features.Care.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>فهرست لیست انتظار (اختیاری: فیلتر پزشک، فقط فعال).</summary>
public sealed class ListWaitlistUseCase
{
    private readonly IWaitlistRepository _waitlist;
    private readonly ICurrentUser _currentUser;

    public ListWaitlistUseCase(IWaitlistRepository waitlist, ICurrentUser currentUser)
    {
        _waitlist = waitlist;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<WaitlistEntryDto>> ExecuteAsync(Guid? doctorId, bool onlyActive,
        CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.CareRead);

        var rows = await _waitlist.ListAsync(doctorId, onlyActive, cancellationToken);
        return rows
            .Select(row => new WaitlistEntryDto
            {
                Id = row.Id,
                PatientId = row.PatientId,
                PatientName = row.PatientName,
                DoctorId = row.DoctorId,
                DoctorName = row.DoctorName,
                PreferredDateUtc = row.PreferredDateUtc,
                Status = row.Status,
                Note = row.Note,
                CreatedAt = row.CreatedAt,
            })
            .ToList();
    }
}
