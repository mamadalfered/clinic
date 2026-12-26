using Clinic.Application.Common.Authorization;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Core.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>حذف پیوند فایل از پروندهٔ بیمار (فایل فیزیکی دست‌نخورده می‌ماند).</summary>
public sealed class RemovePatientAttachmentUseCase
{
    private readonly IClinicalRecordRepository _records;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public RemovePatientAttachmentUseCase(IClinicalRecordRepository records, IUnitOfWork unitOfWork,
        ICurrentUser currentUser)
    {
        _records = records;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task ExecuteAsync(Guid attachmentId, CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.CareWrite);

        if (!await _records.RemoveAttachmentAsync(attachmentId, cancellationToken))
            throw new NotFoundException("پیوست پیدا نشد.");

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
