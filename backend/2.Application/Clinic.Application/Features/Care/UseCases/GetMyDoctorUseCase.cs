using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Core.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>
/// رکورد پزشکِ متصل به حساب کاربری جاری. اگر لینک نباشد و شمارهٔ تماسِ تأییدشدهٔ
/// کاربر با یک پزشک یکی باشد، خودکار لینک می‌شود. در غیر این صورت null برمی‌گردد.
/// </summary>
public sealed class GetMyDoctorUseCase
{
    private readonly IDoctorRepository _doctors;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public GetMyDoctorUseCase(IDoctorRepository doctors, IUnitOfWork unitOfWork, ICurrentUser currentUser)
    {
        _doctors = doctors;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task<DoctorDto?> ExecuteAsync(CancellationToken cancellationToken = default)
    {
        var userId = _currentUser.RequireUserId();

        var doctor = await _doctors.GetByUserIdAsync(userId, cancellationToken);
        if (doctor is not null)
            return CareMapper.ToDto(doctor);

        var mobile = _currentUser.Mobile;
        if (!string.IsNullOrWhiteSpace(mobile))
        {
            doctor = await _doctors.GetByMobileAsync(mobile, cancellationToken);
            if (doctor is not null)
            {
                doctor.LinkUser(userId, DateTime.UtcNow);
                await _unitOfWork.SaveChangesAsync(cancellationToken);
                return CareMapper.ToDto(doctor);
            }
        }

        return null;
    }
}
