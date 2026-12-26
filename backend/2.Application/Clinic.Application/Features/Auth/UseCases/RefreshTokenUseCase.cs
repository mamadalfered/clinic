using Microsoft.Extensions.Logging;
using Clinic.Application.Common.Helpers;
using Clinic.Application.Features.Auth.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Auth.Interfaces.Repositories;
using Clinic.Core.Interfaces.Repositories;
using Clinic.Core.Interfaces.Services;

namespace Clinic.Application.Features.Auth.UseCases;

/// <summary>
/// تمدید نشست — <c>POST /api/auth/refresh</c>.
///
/// <para>
/// ⚠️⚠️ <b>Reuse Detection:</b> اگر توکنی که قبلاً باطل شده دوباره بیاید، یا
/// توکن دزدیده شده یا کلاینت دو بار درخواست داده. در هر دو حالت همهٔ نشست‌های
/// کاربر باطل می‌شود و کاربر باید دوباره وارد شود. این تنها دفاع واقعی در
/// برابر توکن دزدیده‌شده است.
/// </para>
///
/// <para>
/// ⚠️ ترتیب کار مهم است: <b>اول</b> باطل‌سازی و ذخیره، <b>بعد</b> پرتاب
/// استثنا. اگر برعکس بود، تغییرات باطل‌سازی هرگز ذخیره نمی‌شدند.
/// </para>
/// </summary>
public sealed class RefreshTokenUseCase
{
    private readonly IUserRepository _users;
    private readonly ITokenService _tokenService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditLogService _auditLog;
    private readonly ILogger<RefreshTokenUseCase> _logger;

    public RefreshTokenUseCase(IUserRepository users, ITokenService tokenService,
        IUnitOfWork unitOfWork, IAuditLogService auditLog, ILogger<RefreshTokenUseCase> logger)
    {
        _users = users;
        _tokenService = tokenService;
        _unitOfWork = unitOfWork;
        _auditLog = auditLog;
        _logger = logger;
    }

    public async Task<AuthResponse> ExecuteAsync(RefreshTokenRequest request, string? ipAddress,
        string? userAgent, CancellationToken cancellationToken = default)
    {
        var hash = _tokenService.HashRefreshToken(request.RefreshToken);
        var stored = await _users.GetRefreshTokenByHashAsync(hash, cancellationToken);

        if (stored is null)
            throw new UnauthorizedException(ApiResponseHelper.Localize("auth.sessionInvalid"));

        /* ---------- تشخیص استفادهٔ مجدد ---------- */
        if (stored.RevokedAt is not null)
        {
            _logger.LogWarning(
                "Refresh token reuse detected for user {UserId}. Revoking all sessions.",
                stored.UserId);

            var activeTokens = await _users.GetActiveRefreshTokensAsync(stored.UserId, cancellationToken);
            foreach (var token in activeTokens)
            {
                token.RevokedAt = DateTime.UtcNow;
                token.RevokedByIp = ipAddress;
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            await _auditLog.LogAsync(stored.UserId, AuditActions.AccessDenied, "RefreshToken",
                stored.Id.ToString(), "استفادهٔ مجدد از توکن باطل‌شده — همهٔ نشست‌ها باطل شد.",
                ipAddress, userAgent, cancellationToken);

            throw new UnauthorizedException(ApiResponseHelper.Localize("auth.sessionRevoked"));
        }

        if (stored.ExpiresAt <= DateTime.UtcNow)
            throw new UnauthorizedException(ApiResponseHelper.Localize("auth.sessionExpired"));

        var user = stored.User ?? await _users.GetByIdAsync(stored.UserId, cancellationToken);

        if (user is null || !user.IsActive)
            throw new UnauthorizedException(ApiResponseHelper.Localize("auth.accountUnavailable"));

        var tokens = _tokenService.CreateTokens(user, ipAddress);

        /* ---------- چرخش: باطل‌کردن قبلی و ثبت توکن تازه ---------- */
        stored.RevokedAt = DateTime.UtcNow;
        stored.RevokedByIp = ipAddress;

        var replacement = new Core.Features.Auth.Entities.RefreshToken
        {
            UserId = user.Id,
            TokenHash = _tokenService.HashRefreshToken(tokens.RefreshToken),
            ExpiresAt = tokens.RefreshTokenExpiresAt,
            CreatedByIp = ipAddress,
        };

        stored.ReplacedByTokenId = replacement.Id;
        await _users.AddRefreshTokenAsync(replacement, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _auditLog.LogAsync(user.Id, AuditActions.TokenRefreshed, "RefreshToken",
            replacement.Id.ToString(), "نشست تمدید شد.", ipAddress, userAgent, cancellationToken);

        return new AuthResponse
        {
            AccessToken = tokens.AccessToken,
            AccessTokenExpiresAt = tokens.AccessTokenExpiresAt,
            RefreshToken = tokens.RefreshToken,
            RefreshTokenExpiresAt = tokens.RefreshTokenExpiresAt,
            User = AuthMapper.ToDto(user, RolePermissions.ForRoles(user.RoleKeys)),
        };
    }
}
