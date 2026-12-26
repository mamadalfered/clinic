using Clinic.Application.Common.Authorization;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Core.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>حذف یک استثنای برنامهٔ حضور.</summary>
public sealed class RemoveScheduleExceptionUseCase
{
    private readonly IDoctorRepository _doctors;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public RemoveScheduleExceptionUseCase(IDoctorRepository doctors, IUnitOfWork unitOfWork, ICurrentUser currentUser)
    {
        _doctors = doctors;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task ExecuteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.CareWrite);
        var exception = await _doctors.GetExceptionAsync(id, cancellationToken)
            ?? throw new NotFoundException("استثنا پیدا نشد.");
        await _doctors.RemoveExceptionAsync(exception, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
