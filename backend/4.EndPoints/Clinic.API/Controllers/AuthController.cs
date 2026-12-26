using Clinic.API.Common;
using Clinic.Application.Common.Helpers;
using Clinic.Application.Features.Auth.DTOs;
using Clinic.Application.Features.Auth.UseCases;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Clinic.API.Controllers;

/// <summary>
/// احراز هویت — ورود با رمز، OTP موبایل، تمدید نشست و نمای کاربر جاری.
/// </summary>
[ApiController]
[Route("api/auth")]
[Produces("application/json")]
public sealed class AuthController : ControllerBase
{
    private readonly LoginUseCase _login;
    private readonly RefreshTokenUseCase _refresh;
    private readonly LogoutUseCase _logout;
    private readonly GetCurrentUserUseCase _me;
    private readonly UpdateMyProfileUseCase _updateProfile;
    private readonly RequestOtpUseCase _requestOtp;
    private readonly VerifyOtpUseCase _verifyOtp;
    private readonly CompleteProfileUseCase _completeProfile;
    private readonly ListRolesUseCase _roles;
    private readonly ICurrentUser _currentUser;

    public AuthController(LoginUseCase login, RefreshTokenUseCase refresh, LogoutUseCase logout,
        GetCurrentUserUseCase me, UpdateMyProfileUseCase updateProfile,
        RequestOtpUseCase requestOtp, VerifyOtpUseCase verifyOtp,
        CompleteProfileUseCase completeProfile, ListRolesUseCase roles,
        ICurrentUser currentUser)
    {
        _login = login;
        _refresh = refresh;
        _logout = logout;
        _me = me;
        _updateProfile = updateProfile;
        _requestOtp = requestOtp;
        _verifyOtp = verifyOtp;
        _completeProfile = completeProfile;
        _roles = roles;
        _currentUser = currentUser;
    }

    /// <summary>ورود با ایمیل/رمز — فقط حساب‌های مدیریتی رمز دارند.</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-strict")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request,
        CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Success(
            await _login.ExecuteAsync(request, Ip(), UserAgent(), cancellationToken)));

    /// <summary>تمدید نشست با Refresh Token.</summary>
    [HttpPost("refresh")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-strict")]
    public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequest request,
        CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Success(
            await _refresh.ExecuteAsync(request, Ip(), UserAgent(), cancellationToken)));

    /// <summary>خروج از نشست جاری یا همهٔ نشست‌ها.</summary>
    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout([FromBody] LogoutRequest request,
        CancellationToken cancellationToken)
    {
        var userId = _currentUser.UserId ?? Guid.Empty;
        await _logout.ExecuteAsync(userId, request ?? new LogoutRequest(), Ip(), UserAgent(),
            cancellationToken);
        return Ok(ApiResponseHelper.Success());
    }

    /// <summary>کاربر جاری با نقش و مجوز.</summary>
    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> Me(CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Success(
            await _me.ExecuteAsync(_currentUser.UserId ?? Guid.Empty, cancellationToken)));

    /// <summary>ویرایش نام نمایشی.</summary>
    [HttpPut("me")]
    [Authorize]
    public async Task<IActionResult> UpdateMe([FromBody] UpdateProfileRequest request,
        CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Success(
            await _updateProfile.ExecuteAsync(request, cancellationToken)));

    /// <summary>درخواست کد یک‌بارمصرف برای موبایل.</summary>
    [HttpPost("otp/request")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-strict")]
    public async Task<IActionResult> RequestOtp([FromBody] RequestOtpRequest request,
        CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Success(
            await _requestOtp.ExecuteAsync(request, Ip(), cancellationToken)));

    /// <summary>بررسی کد و ساخت نشست.</summary>
    [HttpPost("otp/verify")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-strict")]
    public async Task<IActionResult> VerifyOtp([FromBody] VerifyOtpRequest request,
        CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Success(
            await _verifyOtp.ExecuteAsync(request, Ip(), UserAgent(), cancellationToken)));

    /// <summary>تکمیل پروفایل بعد از اولین ورود.</summary>
    [HttpPost("complete-profile")]
    [Authorize]
    public async Task<IActionResult> CompleteProfile([FromBody] CompleteProfileRequest request,
        CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Success(await _completeProfile.ExecuteAsync(
            request, _currentUser.UserId ?? Guid.Empty, Ip(), UserAgent(), cancellationToken)));

    /// <summary>کاتالوگ نقش‌های قابل انتخاب.</summary>
    [HttpGet("roles")]
    [AllowAnonymous]
    public IActionResult Roles() => Ok(ApiResponseHelper.Success(_roles.Execute()));

    private string? Ip() => HttpContext.Connection.RemoteIpAddress?.ToString();

    private string? UserAgent() => Request.Headers.UserAgent.ToString();
}
