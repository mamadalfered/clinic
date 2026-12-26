using Clinic.Core.Common;

namespace Clinic.Core.Features.Auth.Entities;

/// <summary>هدف کد یک‌بارمصرف — کد ورود با کد تکمیل پروفایل یکی نیست.</summary>
public static class OtpPurposes
{
    public const string Login = "login";
    public const string CompleteProfile = "complete-profile";

    public static readonly IReadOnlyCollection<string> All = new[] { Login, CompleteProfile };
}

/// <summary>
/// کد یک‌بارمصرف ورود (OTP) — ADR-015.
///
/// <para>
/// ⚠️ کد خام هرگز ذخیره نمی‌شود؛ فقط هش. علت دوگانه است: نشت دیتابیس نباید
/// یعنی گرفتن حساب، و اپراتور/پشتیبان نباید بتواند کد کاربر را بخواند.
/// </para>
///
/// <para>
/// ⚠️ سه سقف هم‌زمان اعمال می‌شود: انقضا، تعداد تلاش، و مصرف یک‌بار. حذف
/// هر یک یعنی حملهٔ جست‌وجوی کد ۶ رقمی (یک میلیون حالت، اما با تلاش نامحدود
/// عملی است).
/// </para>
/// </summary>
public sealed class OtpCode : BaseEntity
{
    public const int MaxAttempts = 5;
    public const int LifetimeSeconds = 120;
    public const int CodeLength = 6;

    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Mobile { get; private set; } = string.Empty;
    public string CodeHash { get; private set; } = string.Empty;
    public string Purpose { get; private set; } = OtpPurposes.Login;
    public DateTime ExpiresAt { get; private set; }
    public int Attempts { get; private set; }
    public DateTime? ConsumedAt { get; private set; }
    public string? RequestedIp { get; private set; }

    private OtpCode() { } // EF

    public static OtpCode Create(string? mobile, string? codeHash, string purpose,
        DateTime nowUtc, int lifetimeSeconds, string? requestedIp)
    {
        var normalizedMobile = MobileNumbers.Require(mobile);

        if (string.IsNullOrWhiteSpace(codeHash))
            throw new Exceptions.AppValidationException("هش کد یک‌بارمصرف نامعتبر است.");

        if (!OtpPurposes.All.Contains(purpose))
            throw new Exceptions.AppValidationException("هدف کد یک‌بارمصرف نامعتبر است.");

        if (lifetimeSeconds is <= 0 or > 600)
            throw new Exceptions.AppValidationException("مدت اعتبار کد بین ۱ تا ۶۰۰ ثانیه است.");

        return new OtpCode
        {
            Mobile = normalizedMobile,
            CodeHash = codeHash!,
            Purpose = purpose,
            ExpiresAt = nowUtc.AddSeconds(lifetimeSeconds),
            RequestedIp = requestedIp,
            CreatedAt = nowUtc,
        };
    }

    public bool IsUsable(DateTime nowUtc) =>
        ConsumedAt is null && Attempts < MaxAttempts && ExpiresAt > nowUtc;

    public bool IsExpired(DateTime nowUtc) => ExpiresAt <= nowUtc;

    /// <summary>ثبت تلاش ناموفق. بعد از سقف تلاش، کد دیگر قابل استفاده نیست.</summary>
    public void RegisterFailedAttempt(DateTime nowUtc)
    {
        Attempts++;
        UpdatedAt = nowUtc;
    }

    public void Consume(DateTime nowUtc)
    {
        ConsumedAt = nowUtc;
        UpdatedAt = nowUtc;
    }
}
