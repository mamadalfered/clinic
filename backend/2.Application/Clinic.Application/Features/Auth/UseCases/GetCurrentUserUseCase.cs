using Clinic.Application.Common.Helpers;
using Clinic.Application.Features.Auth.DTOs;
using Clinic.Core.Common.Security;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Auth.Interfaces.Repositories;

namespace Clinic.Application.Features.Auth.UseCases;

/// <summary>
/// کاربر جاری — <c>GET /api/auth/me</c>.
/// مجوزها از نقش‌های دیتابیس محاسبه می‌شوند، نه از Claim توکن؛ پس اگر
/// دسترسی کاربر در پنل ادمین عوض شود، در اولین بازخوانی دیده می‌شود.
/// </summary>
public sealed class GetCurrentUserUseCase
{
    private readonly IUserRepository _users;

    public GetCurrentUserUseCase(IUserRepository users) => _users = users;

    public async Task<UserDto> ExecuteAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await _users.GetByIdAsync(userId, cancellationToken);

        if (user is null || !user.IsActive)
            throw new UnauthorizedException(ApiResponseHelper.Localize("auth.accountUnavailable"));

        return AuthMapper.ToDto(user, RolePermissions.ForRoles(user.RoleKeys));
    }
}
