namespace Clinic.API.Middleware;

/// <summary>
/// هدرهای امنیتی روی همهٔ پاسخ‌ها.
///
/// <para>
/// ⚠️ CSP این‌جا برای پاسخ JSON سخت‌گیرانه است (<c>default-src 'none'</c>).
/// اگر روزی از همین دامنه HTML سرو کردی، CSP را در Nginx/فرانت تنظیم کن، نه
/// این‌جا؛ وگرنه صفحهٔ فرانت بالا نمی‌آید.
/// </para>
/// </summary>
public sealed class SecurityHeadersMiddleware
{
    private readonly RequestDelegate _next;

    public SecurityHeadersMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context)
    {
        var headers = context.Response.Headers;

        headers["X-Content-Type-Options"] = "nosniff";
        headers["X-Frame-Options"] = "DENY";
        headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
        headers["Permissions-Policy"] = "geolocation=(), microphone=(), camera=(), payment=()";
        headers["Content-Security-Policy"] =
            "default-src 'none'; frame-ancestors 'none'; base-uri 'none'; form-action 'none'";
        headers["X-Robots-Tag"] = "noindex, nofollow";

        // حذف هدرهایی که فناوری سرور را افشا می‌کنند
        headers.Remove("Server");
        headers.Remove("X-Powered-By");

        if (context.Request.IsHttps)
            headers["Strict-Transport-Security"] = "max-age=31536000; includeSubDomains";

        await _next(context);
    }
}
