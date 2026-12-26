using Clinic.Application.Features.Auth.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Features.Auth.Interfaces.Repositories;
using Clinic.Core.Interfaces.Repositories;
using Clinic.Core.Interfaces.Services;

namespace Clinic.Application.Features.Auth.UseCases;

/// <summary>
/// خروج از حساب — <c>POST /api/auth/logout</c>.
///
/// <para>
/// ⚠️ idempotent است: توکن ناموجود یا قبلاً باطل‌شده خطا نمی‌دهد. کاربری که
/// دکمهٔ خروج را دو بار می‌زند نباید پیام خطا ببیند.
/// </para>
/// </summary>
public sealed class LogoutUseCase
{
    private readonly IUserRepository _users;
    private readonly ITokenService _tokenService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditLogService _auditLog;

    public LogoutUseCase(IUserRepository users, ITokenService tokenService,
        IUnitOfWork unitOfWork, IAuditLogService auditLog)
    {
        _users = users;
        _tokenService = tokenService;
        _unitOfWork = unitOfWork;
        _auditLog = auditLog;
    }

    public async Task ExecuteAsync(Guid userId, LogoutRequest request, string? ipAddress,
        string? userAgent, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        if (request.AllDevices)
        {
            var active = await _users.GetActiveRefreshTokensAsync(userId, cancellationToken);
            foreach (var token in active)
            {
                token.RevokedAt = now;
                token.RevokedByIp = ipAddress;
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        else if (!string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            var hash = _tokenService.HashRefreshToken(request.RefreshToken);
            var stored = await _users.GetRefreshTokenByHashAsync(hash, cancellationToken);

            /* ⚠️ بررسی مالکیت: توکن متعلق به کاربر دیگری نباید با نشست من
               باطل شود. */
            if (stored is not null && stored.UserId == userId && stored.RevokedAt is null)
            {
                stored.RevokedAt = now;
                stored.RevokedByIp = ipAddress;
                await _unitOfWork.SaveChangesAsync(cancellationToken);
            }
        }

        await _auditLog.LogAsync(userId, AuditActions.Logout, "User", userId.ToString(),
            request.AllDevices ? "خروج از همهٔ دستگاه‌ها." : "خروج از دستگاه جاری.",
            ipAddress, userAgent, cancellationToken);
    }
}
