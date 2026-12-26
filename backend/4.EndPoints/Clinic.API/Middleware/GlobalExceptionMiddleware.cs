using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Localization;
using Clinic.API.Localization;
using Clinic.Application.Common.Helpers;
using Clinic.Core.Common;
using Clinic.Core.Exceptions;
using Clinic.Core.Interfaces.Services;

namespace Clinic.API.Middleware;

/// <summary>
/// مدیریت متمرکز خطا — هیچ Controllerی try/catch ندارد.
///
/// <para>نگاشت استثناها به کد وضعیت:</para>
/// <list type="bullet">
/// <item>UnauthorizedException → 401</item>
/// <item>AppValidationException / ValidationException → 400 + errors</item>
/// <item>DomainException → 400</item>
/// <item>ForbiddenException → 403</item>
/// <item>NotFoundException → 404</item>
/// <item>ConcurrencyException → 409</item>
/// <item>ServiceUnavailableException → 503</item>
/// <item>سایر → 500 با پیام عمومی</item>
/// </list>
///
/// <para>
/// ⚠️⚠️ پیام خام استثناهای غیرمنتظره هرگز به کاربر نمی‌رود؛ متن کامل فقط
/// در لاگ است. پیام خام می‌تواند نام ستون، مسیر فایل یا کلید پیکربندی را لو
/// بدهد و پاسخ خطا را به «راهنمای نفوذ» تبدیل کند.
/// </para>
/// </summary>
public sealed class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;
    private readonly IWebHostEnvironment _environment;
    private readonly IStringLocalizer<SharedResource> _localizer;

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger,
        IWebHostEnvironment environment, IStringLocalizer<SharedResource> localizer)
    {
        _next = next;
        _logger = logger;
        _environment = environment;
        _localizer = localizer;
    }

    public async Task InvokeAsync(HttpContext context, IAuditLogService auditLog)
    {
        try
        {
            await _next(context);
        }
        catch (Exception exception)
        {
            if (context.Response.HasStarted)
            {
                _logger.LogError(exception,
                    "Unhandled exception after response started. CorrelationId={CorrelationId}",
                    CorrelationIdMiddleware.GetCorrelationId(context));
                throw;
            }

            await HandleAsync(context, exception, auditLog);
        }
    }

    private async Task HandleAsync(HttpContext context, Exception exception, IAuditLogService auditLog)
    {
        var correlationId = CorrelationIdMiddleware.GetCorrelationId(context);
        var (statusCode, message, errors) = MapException(exception, _localizer);

        var isInternalFault = statusCode >= StatusCodes.Status500InternalServerError;

        if (isInternalFault)
        {
            _logger.LogError(exception,
                "Server error. Method={Method} Path={Path} CorrelationId={CorrelationId}",
                context.Request.Method, context.Request.Path, correlationId);
        }
        else
        {
            _logger.LogWarning(
                "Client error {StatusCode}. Method={Method} Path={Path} Message={Message} CorrelationId={CorrelationId}",
                statusCode, context.Request.Method, context.Request.Path, exception.Message, correlationId);
        }

        // ثبت رویداد امنیتی برای رد دسترسی — به‌صورت best-effort
        if (statusCode is StatusCodes.Status401Unauthorized or StatusCodes.Status403Forbidden)
        {
            try
            {
                await auditLog.LogAsync(ResolveUserId(context), AuditActions.AccessDenied, "API",
                    context.Request.Path.ToString(),
                    $"دسترسی رد شد ({statusCode}) — {exception.Message}",
                    context.Connection.RemoteIpAddress?.ToString(),
                    context.Request.Headers.UserAgent.ToString());
            }
            catch (Exception auditException)
            {
                _logger.LogError(auditException, "ثبت حسابرسی رد دسترسی شکست خورد.");
            }
        }

        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json; charset=utf-8";

        var response = ApiResponseHelper.Error(
            message,
            errors,
            details: _environment.IsDevelopment() && isInternalFault ? exception.ToString() : null);

        response.CorrelationId = correlationId;

        var json = JsonSerializer.Serialize(response, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        });

        await context.Response.WriteAsync(json, Encoding.UTF8);
    }

    private static (int StatusCode, string Message, List<string>? Errors) MapException(
        Exception exception, IStringLocalizer<SharedResource> localizer) =>
        exception switch
        {
            UnauthorizedException => (StatusCodes.Status401Unauthorized, exception.Message, null),

            AppValidationException validation => (StatusCodes.Status400BadRequest, validation.Message,
                validation.Errors.Count > 0 ? validation.Errors : null),

            FluentValidation.ValidationException fluent => (StatusCodes.Status400BadRequest,
                localizer["api.invalidModel"].Value,
                fluent.Errors.Select(error => error.ErrorMessage)
                    .Where(message => !string.IsNullOrWhiteSpace(message))
                    .Distinct()
                    .ToList()),

            DomainException => (StatusCodes.Status400BadRequest, exception.Message, null),

            ForbiddenException => (StatusCodes.Status403Forbidden, exception.Message, null),

            NotFoundException => (StatusCodes.Status404NotFound, exception.Message, null),

            ConcurrencyException => (StatusCodes.Status409Conflict, exception.Message, null),

            ServiceUnavailableException => (StatusCodes.Status503ServiceUnavailable, exception.Message, null),

            /* ⚠️ ArgumentException یعنی «شکل درخواست غلط است» ولی پیام خامش
               ممکن است جزئیات داخلی را لو بدهد؛ پیام عمومی + لاگ کامل. */
            ArgumentException => (StatusCodes.Status400BadRequest,
                localizer["api.invalidRequest"].Value, null),

            /* ⚠️ InvalidOperationException یعنی باگ سرور، نه اشتباه کاربر.
               نگاشت به ۴۰۰ هم پیام داخلی را لو می‌داد و هم خطای سرور را
               «تقصیر کلاینت» نشان می‌داد. */
            InvalidOperationException => (StatusCodes.Status500InternalServerError,
                localizer["api.unexpected"].Value, null),

            _ => (StatusCodes.Status500InternalServerError,
                localizer["api.unexpected"].Value, null),
        };

    private static Guid? ResolveUserId(HttpContext context)
    {
        var raw = context.User.FindFirst(AuthClaims.UserId)?.Value
                  ?? context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

        return Guid.TryParse(raw, out var id) ? id : null;
    }
}
