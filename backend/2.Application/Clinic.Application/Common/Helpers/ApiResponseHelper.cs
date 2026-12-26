namespace Clinic.Application.Common.Helpers;

using Clinic.Application.Common.DTOs;

/// <summary>
/// سازندهٔ پاسخ‌های استاندارد — همهٔ Endpointها و Middlewareها از این‌جا
/// استفاده می‌کنند تا شکل پاسخ یکسان بماند.
///
/// <para>
/// ⚠️ پیام پیش‌فرضِ متدهای این کلاس (وقتی فراخوان پیام صریح نمی‌دهد) از
/// کلیدهای منابع ترجمه می‌شود. لایهٔ Application به ASP.NET Localization
/// وابسته نیست؛ در شروع برنامه یک تابع ترجمه با
/// <see cref="UseLocalizer"/> تزریق می‌شود. اگر تزریق نشود (مثلاً تست واحد)،
/// همان متن فارسی قبلی برگردانده می‌شود.
/// </para>
/// <para>
/// ⚠️ پیام‌های صریحی که فیچرها می‌فرستند هنوز ترجمه نمی‌شوند؛ مهاجرت آن‌ها
/// تدریجی است و در docs/ERROR-HANDLING.md ثبت شده است.
/// </para>
/// </summary>
public static class ApiResponseHelper
{
    private static readonly Dictionary<string, string> PersianFallbacks = new()
    {
        ["api.success"] = "عملیات با موفقیت انجام شد.",
        ["api.created"] = "با موفقیت ایجاد شد.",
        ["api.unauthorized"] = "احراز هویت لازم است یا توکن منقضی شده است.",
        ["api.forbidden"] = "شما به این بخش دسترسی ندارید.",
    };

    private static Func<string, string>? _localize;

    /// <summary>
    /// اتصال ترجمهٔ منابع در شروع برنامه — یک‌بار در Program فراخوانی می‌شود.
    /// همان تابع در <see cref="Clinic.Core.Common.Localization.UserMessages"/> هم
    /// تنظیم می‌شود تا موجودیت‌های دامنه (که به لایهٔ Application دسترسی ندارند)
    /// هم پیام کاربرپسند را ترجمه‌شده بدهند.
    /// </summary>
    public static void UseLocalizer(Func<string, string> localize)
    {
        _localize = localize;
        Clinic.Core.Common.Localization.UserMessages.UseLocalizer(localize);
    }

    /// <summary>
    /// ترجمهٔ یک کلید از منابع مشترک — برای پیام‌های user-facing فیچرها
    /// (استثنا و Validator) به‌جای hardcode. با آرگومان، الگوی <c>{0}</c> پر
    /// می‌شود. در API همیشه تزریق شده است؛ خارج از API (تست واحد) کلیدهای
    /// مرکزی متن فارسی قبلی و بقیه خود کلید را برمی‌گردانند.
    /// </summary>
    public static string Localize(string key, params object[] args)
    {
        var clinic = _localize?.Invoke(key) ?? PersianFallbacks.GetValueOrDefault(key, key);
        return args.Length == 0 ? clinic : string.Format(clinic, args);
    }

    public static ApiResponse Success(string? message = null)
        => new() { Success = true, Message = message ?? Localize("api.success") };

    public static ApiResponse<T> Success<T>(T data, string? message = null)
        => new() { Success = true, Message = message ?? Localize("api.success"), Data = data };

    public static ApiResponse<T> Created<T>(T data, string? message = null)
        => new() { Success = true, Message = message ?? Localize("api.created"), Data = data };

    public static ApiResponse Error(string message, List<string>? errors = null, string? details = null)
        => new()
        {
            Success = false,
            Message = message,
            Errors = errors is { Count: > 0 } ? errors : null,
            Details = details,
        };

    public static ApiResponse Unauthorized(string? message = null)
        => Error(message ?? Localize("api.unauthorized"));

    public static ApiResponse Forbidden(string? message = null)
        => Error(message ?? Localize("api.forbidden"));
}
