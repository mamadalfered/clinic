namespace Clinic.Core.Interfaces.Services;

/// <summary>
/// سیاست کد یک‌بارمصرف — مقادیر از پیکربندی می‌آیند تا تغییرشان بدون
/// تغییر کد ممکن باشد (ADR-015).
/// </summary>
public interface IOtpSettings
{
    int CodeLength { get; }
    int LifetimeSeconds { get; }
    int MaxAttempts { get; }

    /// <summary>
    /// آیا کد تولیدشده در پاسخ API برگردد؟ فقط Development. در تولید باید
    /// <c>false</c> باشد، وگرنه کد ورود در پاسخ HTTP افشا می‌شود.
    /// </summary>
    bool ExposeCodeInResponse { get; }
}

/// <summary>
/// ارسال پیامک. پیاده‌سازی ملی‌پیامک با `MelipayamakSmsSender`؛ اگر پیکربندی
/// نباشد رفتار لاگ‌محور (توسعه) دارد. اتصال تأمین‌کنندهٔ دیگر یک پیاده‌سازی
/// تازه است و UseCaseها عوض نمی‌شوند.
/// </summary>
public interface ISmsSender
{
    Task SendOtpAsync(string mobile, string code, CancellationToken cancellationToken = default);

    /// <summary>ارسال پیامک دلخواه. شناسهٔ پیام ارائه‌دهنده یا null برمی‌گرداند.</summary>
    Task<string?> SendAsync(string mobile, string body, CancellationToken cancellationToken = default);
}
