using Clinic.Application.Common.DTOs;
using Clinic.Application.Common.Helpers;
using Clinic.Core.Common;
using Clinic.Core.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace Clinic.API.Common;

/// <summary>
/// کمک‌کننده‌های Controller — تا هر کنترلر دوباره پوشش پاسخ و خواندن Claim
/// را نسازد (و یک جا اشتباه نکند).
/// </summary>
public static class ControllerExtensions
{
    public static IActionResult OkResponse<T>(this ControllerBase controller, T data,
        string message = "عملیات با موفقیت انجام شد.")
        => controller.Ok(ApiResponseHelper.Success(data, message));

    public static IActionResult OkResponse(this ControllerBase controller,
        string message = "عملیات با موفقیت انجام شد.")
        => controller.Ok(ApiResponseHelper.Success(message));

    public static IActionResult CreatedResponse<T>(this ControllerBase controller, T data,
        string message = "با موفقیت ایجاد شد.")
        => controller.StatusCode(StatusCodes.Status201Created, ApiResponseHelper.Created(data, message));

    /// <summary>
    /// شناسهٔ کاربر از توکن.
    /// ⚠️ اگر Claim نباشد، ۴۰۱ می‌دهیم نه ۴۰۰؛ یعنی «نشست معتبر نیست»،
    /// نه «درخواستت غلط بود».
    /// </summary>
    public static Guid RequireUserId(this ControllerBase controller)
    {
        var raw = controller.User.FindFirst(AuthClaims.UserId)?.Value;

        if (!Guid.TryParse(raw, out var userId) || userId == Guid.Empty)
            throw new UnauthorizedException("نشست شما معتبر نیست. لطفاً دوباره وارد شوید.");

        return userId;
    }

    public static string? ClientIp(this ControllerBase controller) =>
        controller.HttpContext.Connection.RemoteIpAddress?.ToString();

    public static string? UserAgent(this ControllerBase controller)
    {
        var agent = controller.Request.Headers.UserAgent.ToString();
        if (string.IsNullOrWhiteSpace(agent)) return null;
        return agent.Length <= 512 ? agent : agent[..512];
    }
}
