using Clinic.Application.Common.Helpers;
using Clinic.Application.Features.Auth.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Auth.Entities;
using Clinic.Core.Features.Auth.Interfaces.Repositories;
using Clinic.Core.Interfaces.Repositories;
using Clinic.Core.Interfaces.Services;

namespace Clinic.Application.Features.Auth.UseCases;

/// <summary>
/// ویرایش پروفایل کاربر جاری — <c>PUT /api/auth/me</c>.
///
/// <para>
/// فقط «نام نمایشی» عوض می‌شود. موبایل/ایمیل/نقش عمداً از این مسیر بیرون
/// هستند: موبایل مسیر «تغییر حساس» دارد و نقش با <c>roles.manage</c> عوض
/// می‌شود؛ وگرنه کاربر می‌توانست خودش را ارتقا دهد.
/// </para>
/// </summary>
public sealed class UpdateMyProfileUseCase
{
    private readonly IUserRepository _users;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditLogService _auditLog;
    private readonly ICurrentUser _currentUser;

    public UpdateMyProfileUseCase(IUserRepository users, IUnitOfWork unitOfWork,
        IAuditLogService auditLog, ICurrentUser currentUser)
    {
        _users = users;
        _unitOfWork = unitOfWork;
        _auditLog = auditLog;
        _currentUser = currentUser;
    }

    public async Task<UserDto> ExecuteAsync(UpdateProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = _currentUser.UserId
                     ?? throw new UnauthorizedException(ApiResponseHelper.Localize("auth.userNotIdentified"));

        var user = await _users.GetByIdAsync(userId, cancellationToken);

        if (user is null || !user.IsActive)
            throw new UnauthorizedException(ApiResponseHelper.Localize("auth.accountUnavailable"));

        user.UpdateDisplayName(request.FullName, DateTime.UtcNow);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _auditLog.LogAsync(userId, AuditActions.ProfileUpdated, nameof(User), null,
            "پروفایل (نام نمایشی) به‌روزرسانی شد.", _currentUser.IpAddress,
            _currentUser.UserAgent, cancellationToken);

        return AuthMapper.ToDto(user, RolePermissions.ForRoles(user.RoleKeys));
    }
}
