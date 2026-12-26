using Clinic.Application.Common.Authorization;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Core.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>حذف رکورد لیست انتظار.</summary>
public sealed class RemoveWaitlistUseCase
{
    private readonly IWaitlistRepository _waitlist;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public RemoveWaitlistUseCase(IWaitlistRepository waitlist, IUnitOfWork unitOfWork,
        ICurrentUser currentUser)
    {
        _waitlist = waitlist;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task ExecuteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.CareWrite);

        var entry = await _waitlist.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("رکورد لیست انتظار پیدا نشد.");

        entry.Cancel(DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
