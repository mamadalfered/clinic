using System.Security.Cryptography;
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
/// درخواست کد یک‌بارمصرف — <c>POST /api/auth/otp/request</c>.
///
/// <para>
/// ⚠️ پاسخ این Endpoint نمی‌گوید شماره در سامانه هست یا نه؛ همیشه یکسان است.
/// تفاوت پاسخ = افشای فهرست کاربران (User Enumeration).
/// </para>
///
/// <para>
/// ⚠️ کد با <see cref="IPasswordHasher"/> هش می‌شود، نه SHA ساده: SHA ۶ رقم را
/// در چند میلی‌ثانیه brute-force می‌کند، ولی bcrypt با cost ۱۲ گران است. هزینهٔ
/// ~۲۰۰ms به‌ازای هر درخواست OTP با محدودیت نرخ `auth-strict` قابل تحمل است.
/// </para>
///
/// <para>
/// ⚠️ ارسال پیامک بعد از ذخیره انجام می‌شود: اگر ارسال شکست بخورد، کد در DB
/// هست و کاربر می‌تواند «ارسال دوباره» بزند؛ عکس این ترتیب یعنی کدی که
/// ارسال شده ولی در DB نیست (کاربر همیشه «کد نامعتبر» می‌گیرد).
/// </para>
/// </summary>
public sealed class RequestOtpUseCase
{
    private readonly IOtpCodeRepository _codes;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IOtpSettings _settings;
    private readonly ISmsSender _smsSender;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<RequestOtpUseCase> _logger;

    public RequestOtpUseCase(IOtpCodeRepository codes, IPasswordHasher passwordHasher,
        IOtpSettings settings, ISmsSender smsSender, IUnitOfWork unitOfWork,
        ILogger<RequestOtpUseCase> logger)
    {
        _codes = codes;
        _passwordHasher = passwordHasher;
        _settings = settings;
        _smsSender = smsSender;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<OtpChallengeDto> ExecuteAsync(RequestOtpRequest request, string? ipAddress,
        CancellationToken cancellationToken = default, bool exposeCode = false, bool sendSms = true)
    {
        var mobile = MobileNumbers.Require(request.Mobile);
        var purpose = ResolvePurpose(request.Purpose);

        var code = GenerateCode(_settings.CodeLength);
        var now = DateTime.UtcNow;

        var entity = OtpCode.Create(mobile, _passwordHasher.Hash(code), purpose, now,
            _settings.LifetimeSeconds, ipAddress);

        await _codes.AddAsync(entity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        if (sendSms)
        {
            await _smsSender.SendOtpAsync(mobile, code, cancellationToken);
        }

        _logger.LogInformation("OTP requested for {Mobile} (purpose {Purpose}) from {Ip}.",
            MobileNumbers.Mask(mobile), purpose, ipAddress);

        return new OtpChallengeDto
        {
            Mobile = mobile,
            ExpiresInSeconds = _settings.LifetimeSeconds,
            AttemptsRemaining = _settings.MaxAttempts,
            /* ⚠️ طول کد را هم برگردان تا فرانت تعداد خانه‌ها را از سرور بگیرد،
               نه از عدد ثابت ۴ در پروتوتایپ. */
            CodeLength = _settings.CodeLength,
            /* ⚠️ فقط Development یا پنل تستِ کلیددار — در تولید null است و کد فقط پیامک می‌شود. */
            DevCode = (_settings.ExposeCodeInResponse || exposeCode) ? code : null,
        };
    }

    private static string ResolvePurpose(string? rawPurpose)
    {
        var purpose = string.IsNullOrWhiteSpace(rawPurpose) ? OtpPurposes.Login : rawPurpose.Trim();

        if (!OtpPurposes.All.Contains(purpose))
            throw new AppValidationException(ApiResponseHelper.Localize("auth.invalidOtpPurpose"));

        // نقش‌های داخلی با OTP وارد نمی‌شوند (فقط مسیر ورود رمزی بوت‌استرپ).
        return purpose;
    }

    /// <summary>کد عددی با طول پیکربندی — با CSPRNG، نه <c>Random</c>.</summary>
    private static string GenerateCode(int length)
    {
        var max = (int)Math.Pow(10, Math.Clamp(length, 4, 8));
        var value = RandomNumberGenerator.GetInt32(0, max);
        return value.ToString(new string('0', Math.Clamp(length, 4, 8)));
    }
}
