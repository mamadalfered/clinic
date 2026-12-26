using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Core.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>
/// لینک خودکار حساب کاربری جاری به رکورد پزشکی که شمارهٔ تماسش با موبایلِ
/// تأییدشدهٔ کاربر یکی است. فقط با شمارهٔ خودِ کاربر کار می‌کند (نمی‌توان
/// پزشکِ دیگری را با شمارهٔ دلخواه تصاحب کرد).
/// </summary>
public sealed class LinkMyDoctorUseCase
{
    private readonly IDoctorRepository _doctors;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public LinkMyDoctorUseCase(IDoctorRepository doctors, IUnitOfWork unitOfWork, ICurrentUser currentUser)
    {
        _doctors = doctors;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task<DoctorDto> ExecuteAsync(CancellationToken cancellationToken = default)
    {
        var userId = _currentUser.RequireUserId();
        var mobile = _currentUser.Mobile;
        if (string.IsNullOrWhiteSpace(mobile))
            throw new AppValidationException("شمارهٔ تماس این حساب تأیید نشده است.");

        var doctor = await _doctors.GetByMobileAsync(mobile, cancellationToken)
            ?? throw new NotFoundException("پزشکی با این شمارهٔ تماس یافت نشد.");

        if (doctor.UserId != userId)
        {
            doctor.LinkUser(userId, DateTime.UtcNow);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return CareMapper.ToDto(doctor);
    }
}
