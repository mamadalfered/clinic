using Serilog.Context;

namespace Clinic.API.Middleware;

/// <summary>
/// شناسهٔ ردیابی درخواست (Correlation ID).
///
/// <para>
/// هر پاسخ هدر <c>X-Correlation-Id</c> می‌گیرد و همان مقدار در همهٔ لاگ‌های
/// آن درخواست می‌آید. کاربر می‌تواند این شناسه را در گزارش خطا بفرستد و
/// پشتیبانی دقیقاً همان درخواست را در لاگ پیدا کند.
/// </para>
///
/// <para>
/// ⚠️ شناسهٔ ارسالی کلاینت فقط اگر «امن» باشد پذیرفته می‌شود (حروف/عدد/خط
/// تیره، حداکثر ۶۴ کاراکتر)؛ وگرنه با آن می‌توان لاگ را دستکاری کرد
/// (Log Injection).
/// </para>
/// </summary>
public sealed class CorrelationIdMiddleware
{
    public const string HeaderName = "X-Correlation-Id";
    private const string ItemKey = "CorrelationId";

    private readonly RequestDelegate _next;

    public CorrelationIdMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = ResolveCorrelationId(context);

        context.Items[ItemKey] = correlationId;
        context.TraceIdentifier = correlationId;

        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderName] = correlationId;
            return Task.CompletedTask;
        });

        using (LogContext.PushProperty("CorrelationId", correlationId))
        {
            await _next(context);
        }
    }

    public static string? GetCorrelationId(HttpContext context) =>
        context.Items[ItemKey]?.ToString();

    private static string ResolveCorrelationId(HttpContext context)
    {
        if (context.Request.Headers.TryGetValue(HeaderName, out var incoming))
        {
            var value = incoming.ToString();
            if (IsValid(value)) return value;
        }

        return Guid.NewGuid().ToString("N");
    }

    private static bool IsValid(string? value) =>
        !string.IsNullOrWhiteSpace(value)
        && value.Length <= 64
        && value.All(character => char.IsLetterOrDigit(character) || character is '-' or '_');
}
