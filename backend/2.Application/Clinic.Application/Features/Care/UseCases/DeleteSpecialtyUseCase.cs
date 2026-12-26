using Clinic.Application.Common.Authorization;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Core.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>
/// حذف تخصص — فقط وقتی هیچ پزشک/خدمتی به آن متصل نباشد. در غیر این صورت
/// باید غیرفعال شود (تا دادهٔ تاریخی نشکند).
/// </summary>
public sealed class DeleteSpecialtyUseCase
{
    private readonly IClinicSpecialtyRepository _specialties;
    private readonly IDoctorRepository _doctors;
    private readonly IClinicServiceRepository _services;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public DeleteSpecialtyUseCase(IClinicSpecialtyRepository specialties, IDoctorRepository doctors,
        IClinicServiceRepository services, IUnitOfWork unitOfWork, ICurrentUser currentUser)
    {
        _specialties = specialties;
        _doctors = doctors;
        _services = services;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task ExecuteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.SpecialtiesManage);

        var specialty = await _specialties.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("تخصص پیدا نشد.");

        var inUse = await _doctors.CountBySpecialtyAsync(specialty.Key, cancellationToken)
            + await _services.CountBySpecialtyAsync(specialty.Key, cancellationToken);

        if (inUse > 0)
            throw new AppValidationException("این تخصص در حال استفاده است؛ به‌جای حذف آن را غیرفعال کنید.");

        await _specialties.RemoveAsync(specialty, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
