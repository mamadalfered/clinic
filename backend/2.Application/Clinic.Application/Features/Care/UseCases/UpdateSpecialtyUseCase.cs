using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Core.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>ویرایش عنوان/آیکون/ترتیب و فعال‌غیرفعال‌کردن تخصص.</summary>
public sealed class UpdateSpecialtyUseCase
{
    private readonly IClinicSpecialtyRepository _specialties;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public UpdateSpecialtyUseCase(IClinicSpecialtyRepository specialties, IUnitOfWork unitOfWork,
        ICurrentUser currentUser)
    {
        _specialties = specialties;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task<SpecialtyDto> ExecuteAsync(Guid id, SpecialtyUpdateRequest request,
        CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.SpecialtiesManage);

        var specialty = await _specialties.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("تخصص پیدا نشد.");

        specialty.Update(request.Title, request.Icon, request.SortOrder, DateTime.UtcNow);
        specialty.SetActive(request.IsActive, DateTime.UtcNow);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return CareMapper.ToDto(specialty);
    }
}
