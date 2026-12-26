using Clinic.Application.Common.Helpers;
using Clinic.Application.Features.Auth.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Auth.Entities;
using Clinic.Core.Features.Auth.Interfaces.Repositories;
using Clinic.Core.Interfaces.Repositories;
using Clinic.Core.Interfaces.Services;

namespace Clinic.Application.Features.Auth.UseCases;

/// <summary>
/// تکمیل پروفایل و انتخاب نقش — <c>POST /api/auth/complete-profile</c>.
///
/// <para>
/// ⚠️ توکن‌ها دوباره صادر می‌شوند. علت: مجوزهای Claim از نقش‌ها ساخته
/// می‌شوند و نقش کاربر همین حالا عوض شده است؛ اگر توکن قدیمی (بدون نقش)
/// برگردد، کاربر تا ۱۵ دقیقه همه‌چیز را ۴۰۳ می‌گیرد و باگ «دکمه‌ها کار
/// نمی‌کنند» ظاهر می‌شود.
/// </para>
///
/// <para>
/// ⚠️ نقش‌های <c>admin</c>/<c>manager</c> از این مسیر قابل انتخاب نیستند
/// (<see cref="User.CompleteProfile"/> بررسی می‌کند) — وگرنه ارتقای نقش
/// خودکار ممکن می‌شد.
/// </para>
/// </summary>
public sealed class CompleteProfileUseCase
{
    private readonly IUserRepository _users;
    private readonly ITokenService _tokenService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditLogService _auditLog;

    public CompleteProfileUseCase(IUserRepository users, ITokenService tokenService,
        IUnitOfWork unitOfWork, IAuditLogService auditLog)
    {
        _users = users;
        _tokenService = tokenService;
        _unitOfWork = unitOfWork;
        _auditLog = auditLog;
    }

    public async Task<AuthResponse> ExecuteAsync(CompleteProfileRequest request, Guid userId,
        string? ipAddress, string? userAgent, CancellationToken cancellationToken = default)
    {
        var user = await _users.GetByIdAsync(userId, cancellationToken);

        if (user is null || !user.IsActive)
            throw new UnauthorizedException(ApiResponseHelper.Localize("auth.accountUnavailable"));

        var now = DateTime.UtcNow;

        var existing = user.RoleAssignments.FirstOrDefault(item =>
            string.Equals(item.Role, request.RoleKey, StringComparison.OrdinalIgnoreCase));

        if (existing is not null)
        {
            if (existing.Status == UserRoleStatuses.Active)
                throw new DomainException(ApiResponseHelper.Localize("auth.roleAlreadyActive"));
            if (existing.Status == UserRoleStatuses.Pending)
                throw new DomainException(ApiResponseHelper.Localize("auth.rolePendingApproval"));
            if (existing.Status == UserRoleStatuses.Inactive)
                throw new DomainException(ApiResponseHelper.Localize("auth.roleInactive"));
        }

        var role = user.CompleteProfile(request.RoleKey, request.FullName, now,
            request.FirstName, request.LastName);

        /* نقش پایهٔ «کاربر عمومی» برای استفاده از بخش‌های عمومی سایت فعال می‌ماند. */
        if (!string.Equals(role.Role, Clinic.Core.Common.Constants.Roles.User,
                StringComparison.OrdinalIgnoreCase))
        {
            var baseRole = user.RoleAssignments.FirstOrDefault(item =>
                string.Equals(item.Role, Clinic.Core.Common.Constants.Roles.User,
                    StringComparison.OrdinalIgnoreCase));

            if (baseRole is null)
            {
                var baseUserRole = new UserRole
                {
                    UserId = user.Id,
                    Role = Clinic.Core.Common.Constants.Roles.User,
                    Status = UserRoleStatuses.Active,
                    RequestedAt = now,
                };
                await _users.AssignRoleAsync(baseUserRole, cancellationToken);
                user.RoleAssignments.Add(baseUserRole);
            }
            else if (baseRole.Status != UserRoleStatuses.Active)
            {
                baseRole.Status = UserRoleStatuses.Active;
                baseRole.ReviewedAt = now;
            }
        }

        /* ⚠️ نقش با مخزن ثبت می‌شود تا EF آن را Added ببیند؛ سپس به مجموعهٔ
           درون‌حافظه‌ای اضافه می‌شود تا مجوزهای پاسخ از همان نقش ساخته شوند. */
        await _users.AssignRoleAsync(role, cancellationToken);
        user.RoleAssignments.Add(role);

        var tokens = _tokenService.CreateTokens(user, ipAddress);

        await _users.AddRefreshTokenAsync(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = _tokenService.HashRefreshToken(tokens.RefreshToken),
            ExpiresAt = tokens.RefreshTokenExpiresAt,
            CreatedByIp = ipAddress,
        }, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _auditLog.LogAsync(user.Id, AuditActions.ProfileCompleted, nameof(User),
            user.Id.ToString(),
            $"انتخاب نقش «{request.RoleKey}» و تکمیل پروفایل.", ipAddress, userAgent,
            cancellationToken);

        return AuthMapper.ToAuthResponse(user, tokens);
    }
}
