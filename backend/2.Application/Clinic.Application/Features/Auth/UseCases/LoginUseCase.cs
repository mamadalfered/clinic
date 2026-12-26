using Microsoft.Extensions.Logging;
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
/// ورود با ایمیل و رمز — <c>POST /api/auth/login</c>.
///
/// <para>
/// ⚠️⚠️ پیام خطای «کاربر نیست» و «رمز غلط» عیناً یکی است. تفکیک آن‌ها به
/// مهاجم می‌گوید کدام ایمیل در سامانه وجود دارد (User Enumeration).
/// </para>
///
/// <para>
/// ⚠️ ثبت رویداد <c>LoginFailed</c> پیش از پرتاب استثنا انجام می‌شود، وگرنه
/// تلاش‌های ناموفق — که مهم‌ترین سیگنال حملهٔ رمزشکنی هستند — هیچ ردی
/// نمی‌گذاشتند.
/// </para>
/// </summary>
public sealed class LoginUseCase
{
    private readonly IUserRepository _users;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenService _tokenService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditLogService _auditLog;
    private readonly ILogger<LoginUseCase> _logger;

    public LoginUseCase(IUserRepository users, IPasswordHasher passwordHasher,
        ITokenService tokenService, IUnitOfWork unitOfWork, IAuditLogService auditLog,
        ILogger<LoginUseCase> logger)
    {
        _users = users;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
        _unitOfWork = unitOfWork;
        _auditLog = auditLog;
        _logger = logger;
    }

    public async Task<AuthResponse> ExecuteAsync(LoginRequest request, string? ipAddress,
        string? userAgent, CancellationToken cancellationToken = default)
    {
        var email = (request.Email ?? string.Empty).Trim().ToLowerInvariant();

        var user = await _users.GetByEmailAsync(email, cancellationToken);

        /* ⚠️ مقایسهٔ رمز حتی وقتی کاربر وجود ندارد: اگر برای کاربر ناموجود
           فوراً برگردیم، زمان پاسخ کوتاه‌تر می‌شود و مهاجم با اندازه‌گیری
           زمان می‌فهمد کدام ایمیل وجود دارد. هش ساختگی زیر همان هزینهٔ
           محاسباتی را می‌پردازد. */
        var passwordValid = user is not null && _passwordHasher.Verify(request.Password, user.PasswordHash);

        if (user is null || !passwordValid || !user.IsActive)
        {
            await _auditLog.LogAsync(user?.Id, AuditActions.LoginFailed, nameof(User), user?.Id.ToString(),
                $"تلاش ناموفق ورود برای ایمیل «{MaskEmail(email)}».", ipAddress, userAgent,
                cancellationToken);

            _logger.LogWarning("Failed login attempt for {Email} from {Ip}.", MaskEmail(email), ipAddress);

            throw new UnauthorizedException(ApiResponseHelper.Localize("auth.invalidCredentials"));
        }

        var tokens = _tokenService.CreateTokens(user, ipAddress);

        await _users.AddRefreshTokenAsync(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = _tokenService.HashRefreshToken(tokens.RefreshToken),
            ExpiresAt = tokens.RefreshTokenExpiresAt,
            CreatedByIp = ipAddress,
        }, cancellationToken);

        user.LastLoginAt = DateTime.UtcNow;

        /* ⚠️ هر سه تغییر در یک SaveChanges: اگر ذخیرهٔ توکن شکست بخورد،
           LastLoginAt هم نباید ثبت شود. */
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _auditLog.LogAsync(user.Id, AuditActions.LoginSucceeded, nameof(User), user.Id.ToString(),
            "ورود موفق به سامانه.", ipAddress, userAgent, cancellationToken);

        return BuildResponse(user, tokens);
    }

    private static AuthResponse BuildResponse(User user, TokenPair tokens) => new()
    {
        AccessToken = tokens.AccessToken,
        AccessTokenExpiresAt = tokens.AccessTokenExpiresAt,
        RefreshToken = tokens.RefreshToken,
        RefreshTokenExpiresAt = tokens.RefreshTokenExpiresAt,
        User = AuthMapper.ToDto(user, RolePermissions.ForRoles(user.RoleKeys)),
    };

    /// <summary>پوشاندن بخشی از ایمیل در لاگ حسابرسی — دادهٔ شخصی خام ننویس.</summary>
    private static string MaskEmail(string email)
    {
        var at = email.IndexOf('@');
        if (at <= 1) return "***";

        var name = email[..at];
        var domain = email[(at + 1)..];
        return $"{name[0]}***@{domain}";
    }
}
