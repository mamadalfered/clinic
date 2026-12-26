using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Core.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>تغییر وضعیت رکورد لیست انتظار: notified / scheduled / cancelled.</summary>
public sealed class SetWaitlistStatusUseCase
{
    private readonly IWaitlistRepository _waitlist;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public SetWaitlistStatusUseCase(IWaitlistRepository waitlist, IUnitOfWork unitOfWork,
        ICurrentUser currentUser)
    {
        _waitlist = waitlist;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task<WaitlistEntryDto> ExecuteAsync(Guid id, string status,
        CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.CareWrite);

        if (!WaitlistStatuses.IsValid(status))
            throw new AppValidationException("وضعیت لیست انتظار نامعتبر است.");

        var entry = await _waitlist.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("رکورد لیست انتظار پیدا نشد.");

        var now = DateTime.UtcNow;
        switch (status)
        {
            case WaitlistStatuses.Notified: entry.MarkNotified(now); break;
            case WaitlistStatuses.Scheduled: entry.MarkScheduled(now); break;
            case WaitlistStatuses.Cancelled: entry.Cancel(now); break;
            default: throw new AppValidationException("این وضعیت از طریق این عملیات قابل ثبت نیست.");
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return CareMapper.ToDto(entry);
    }
}
