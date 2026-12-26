using Clinic.Application.Common.Helpers;
using Clinic.Application.Features.Auth.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Auth.Entities;
using Clinic.Core.Features.Auth.Interfaces.Repositories;
using Clinic.Core.Interfaces.Repositories;
using Clinic.Core.Interfaces.Services;
using Microsoft.Extensions.Logging;

namespace Clinic.Application.Features.Auth.UseCases;

/// <summary>
/// بررسی کد یک‌بارمصرف و ورود — <c>POST /api/auth/otp/verify</c>.
///
/// <para>
/// ⚠️ اولین ورود، کاربر را می‌سازد (بدون رمز) ولی نقش نمی‌دهد؛ نقش در
/// <c>complete-profile</c> انتخاب می‌شود. اگر این‌جا نقش پیش‌فرض می‌دادیم،
/// کاربر «عمومی» قفل می‌شد و مسیر انتخاب نقش بی‌معنا.
/// </para>
///
/// <para>
/// ⚠️ تفکیک خطاها عمدی است: «کد اشتباه» (با تعداد تلاش باقی‌مانده) با
/// «منقضی» و «تلاش بیش از حد» فرق دارد، چون کاربر باید بداند دوباره درخواست
/// بدهد یا نه. هیچ‌کدام وجود/عدم‌وجود حساب را افشا نمی‌کنند.
/// </para>
/// </summary>
public sealed class VerifyOtpUseCase
{
    private readonly IOtpCodeRepository _codes;
    private readonly IUserRepository _users;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenService _tokenService;
    private readonly IOtpSettings _settings;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditLogService _auditLog;
    private readonly ILogger<VerifyOtpUseCase> _logger;

    public VerifyOtpUseCase(IOtpCodeRepository codes, IUserRepository users,
        IPasswordHasher passwordHasher, ITokenService tokenService, IOtpSettings settings,
        IUnitOfWork unitOfWork, IAuditLogService auditLog, ILogger<VerifyOtpUseCase> logger)
    {
        _codes = codes;
        _users = users;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
        _settings = settings;
        _unitOfWork = unitOfWork;
        _auditLog = auditLog;
        _logger = logger;
    }

    public async Task<AuthResponse> ExecuteAsync(VerifyOtpRequest request, string? ipAddress,
        string? userAgent, CancellationToken cancellationToken = default)
    {
        var mobile = MobileNumbers.Require(request.Mobile);
        var purpose = string.IsNullOrWhiteSpace(request.Purpose)
            ? OtpPurposes.Login
            : request.Purpose.Trim();

        if (!OtpPurposes.All.Contains(purpose))
            throw new AppValidationException(ApiResponseHelper.Localize("auth.invalidOtpPurpose"));

        var code = NormalizeCode(request.Code);
        if (code.Length == 0)
            throw new AppValidationException(ApiResponseHelper.Localize("auth.codeRequired"));

        var entity = await _codes.GetLatestAsync(mobile, purpose, cancellationToken)
            ?? throw new AppValidationException(
                ApiResponseHelper.Localize("auth.noCodeRequested"));

        var now = DateTime.UtcNow;

        if (entity.IsExpired(now))
            throw new AppValidationException(ApiResponseHelper.Localize("auth.codeExpired"));

        if (entity.Attempts >= _settings.MaxAttempts)
            throw new AppValidationException(
                ApiResponseHelper.Localize("auth.tooManyAttempts"));

        if (entity.ConsumedAt is not null)
            throw new AppValidationException(ApiResponseHelper.Localize("auth.codeAlreadyUsed"));

        if (!_passwordHasher.Verify(code, entity.CodeHash))
        {
            entity.RegisterFailedAttempt(now);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            var remaining = _settings.MaxAttempts - entity.Attempts;

            _logger.LogWarning("OTP verification failed for {Mobile}; attempts used {Attempts}.",
                MobileNumbers.Mask(mobile), entity.Attempts);

            throw new AppValidationException(remaining > 0
                ? string.Format(ApiResponseHelper.Localize("auth.invalidCodeWithAttempts"), remaining)
                : ApiResponseHelper.Localize("auth.tooManyAttempts"));
        }

        entity.Consume(now);

        var user = await _users.GetByMobileAsync(mobile, cancellationToken);

        var isNewUser = user is null;

        if (user is null)
        {
            user = new User
            {
                FullName = string.Empty,
                Mobile = mobile,
                Email = string.Empty,
                PasswordHash = string.Empty,
                IsActive = true,
                CreatedAt = now,
            };

            await _users.AddAsync(user, cancellationToken);
        }
        else if (!user.IsActive)
        {
            throw new UnauthorizedException(ApiResponseHelper.Localize("auth.accountDisabled"));
        }

        user.RegisterLogin(now);

        var tokens = _tokenService.CreateTokens(user, ipAddress);

        await _users.AddRefreshTokenAsync(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = _tokenService.HashRefreshToken(tokens.RefreshToken),
            ExpiresAt = tokens.RefreshTokenExpiresAt,
            CreatedByIp = ipAddress,
        }, cancellationToken);

        /* ⚠️ یک SaveChanges برای مصرف کد، ساخت کاربر، ثبت ورود و ذخیرهٔ توکن:
           اگر ذخیره شکست بخورد، کد نباید مصرف‌شده بماند. */
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _auditLog.LogAsync(user.Id, AuditActions.LoginSucceeded, nameof(User),
            user.Id.ToString(),
            isNewUser ? "ثبت‌نام و ورود با کد یک‌بارمصرف." : "ورود با کد یک‌بارمصرف.",
            ipAddress, userAgent, cancellationToken);

        _logger.LogInformation("OTP login succeeded for {Mobile} (new user: {IsNew}).",
            MobileNumbers.Mask(mobile), isNewUser);

        return AuthMapper.ToAuthResponse(user, tokens);
    }

    /// <summary>ارقام فارسی/عربی و فاصله را به کد عددی لاتین تبدیل می‌کند.</summary>
    private static string NormalizeCode(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return string.Empty;

        var buffer = new System.Text.StringBuilder(raw.Length);

        foreach (var character in raw)
        {
            var digit = character switch
            {
                >= '۰' and <= '۹' => (char)('0' + (character - '۰')),
                >= '٠' and <= '٩' => (char)('0' + (character - '٠')),
                >= '0' and <= '9' => character,
                _ => '\0',
            };

            if (digit != '\0') buffer.Append(digit);
        }

        return buffer.ToString();
    }
}
