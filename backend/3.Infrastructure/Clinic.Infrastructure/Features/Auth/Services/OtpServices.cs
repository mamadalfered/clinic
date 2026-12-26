using Clinic.Core.Interfaces.Services;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Clinic.Infrastructure.Features.Auth.Services;

/// <summary>
/// سیاست OTP از پیکربندی (<c>Otp:*</c>).
///
/// <para>
/// ⚠️ <c>ExposeCodeInResponse</c> فقط بیرون از Production (Development و
/// Staging) و با تنظیم صریح روشن می‌شود؛ در Production حتی اگر تنظیمات
/// اشتباهاً <c>true</c> باشد، کد در پاسخ HTTP برنمی‌گردد. برای Staging فقط
/// سرور تستِ دسترسی‌محدود از این حالت استفاده کند.
/// </para>
/// </summary>
public sealed class OtpSettings : IOtpSettings
{
    public OtpSettings(Microsoft.Extensions.Configuration.IConfiguration configuration,
        IHostEnvironment environment)
    {
        CodeLength = Clamp(ReadInt(configuration, "Otp:CodeLength", 6), 4, 8);
        LifetimeSeconds = Clamp(ReadInt(configuration, "Otp:LifetimeSeconds", 120), 30, 600);
        MaxAttempts = Clamp(ReadInt(configuration, "Otp:MaxAttempts", 5), 1, 10);

        var exposeConfigured = bool.TryParse(configuration["Otp:ExposeCodeInResponse"], out var expose)
            && expose;
        var allowInProduction = bool.TryParse(
            configuration["Otp:AllowCodeInProduction"], out var allowed) && allowed;

        /* در Production فقط با اجازهٔ صریح و برای سرور تست؛ پیش‌فرض هرگز. */
        ExposeCodeInResponse = exposeConfigured
            && (!environment.IsProduction() || allowInProduction);
    }

    public int CodeLength { get; }
    public int LifetimeSeconds { get; }
    public int MaxAttempts { get; }
    public bool ExposeCodeInResponse { get; }

    private static int Clamp(int value, int min, int max) => Math.Clamp(value, min, max);

    /* ⚠️ عمداً از Binder استفاده نمی‌شود تا Infrastructure به بستهٔ تازه
       وابسته نشود؛ خواندن رشته + TryParse همین کار را می‌کند. */
    private static int ReadInt(Microsoft.Extensions.Configuration.IConfiguration configuration,
        string key, int fallback) =>
        int.TryParse(configuration[key], out var value) ? value : fallback;
}

/// <summary>
/// ارسال پیامک Noop — برای توسعه و تست.
///
/// <para>
/// ⚠️ کد OTP در لاگ <b>فقط در Development</b> نوشته می‌شود؛ در تولید لاگ
/// نباید حاوی کد ورود باشد (نشت لاگ = گرفتن حساب).
/// </para>
/// </summary>
public sealed class NoopSmsSender : ISmsSender
{
    private readonly IHostEnvironment _environment;
    private readonly ILogger<NoopSmsSender> _logger;

    public NoopSmsSender(IHostEnvironment environment, ILogger<NoopSmsSender> logger)
    {
        _environment = environment;
        _logger = logger;
    }

    public Task SendOtpAsync(string mobile, string code, CancellationToken cancellationToken = default)
    {
        if (_environment.IsDevelopment())
        {
            _logger.LogInformation("پیامک شبیه‌سازی‌شده: کد {Code} برای {Mobile}.", code, mobile);
        }
        else
        {
            _logger.LogWarning(
                "ISmsSender پیاده‌سازی واقعی ندارد؛ کد برای {Mobile} ارسال نشد.", mobile);
        }

        return Task.CompletedTask;
    }

    public Task<string?> SendAsync(string mobile, string body, CancellationToken cancellationToken = default)
    {
        _logger.LogWarning("ISmsSender Noop: پیامک به {Mobile} ارسال نشد.", mobile);
        return Task.FromResult<string?>(null);
    }
}
