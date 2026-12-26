using Clinic.Core.Common;
using Clinic.Core.Exceptions;

namespace Clinic.Core.Features.Care.Entities;

/// <summary>
/// بیمار کلینیک — با شمارهٔ موبایل یکتا شناسایی می‌شود.
///
/// <para>
/// ⚠️ شمارهٔ موبایل کلید طبیعی بیمار است: ورود بیمار با موبایل + کد یک‌بارمصرف
/// انجام می‌شود و منشی هم بیمار حضوری را با همان موبایل پیدا می‌کند. تکراری
/// بودنش یعنی دو پرونده برای یک نفر و تاریخچهٔ بالینی ناقص.
/// </para>
/// </summary>
public sealed class Patient : BaseEntity
{
    public const int FullNameMaxLength = 150;
    public const int MobileLength = 11;
    public const int NationalCodeLength = 10;
    public const int NoteMaxLength = 1000;

    public Guid Id { get; private set; } = Guid.NewGuid();
    public string FullName { get; private set; } = string.Empty;
    public string Mobile { get; private set; } = string.Empty;
    public string? NationalCode { get; private set; }
    public DateTime? BirthDate { get; private set; }
    public string? Gender { get; private set; }
    public Guid? UserId { get; private set; }
    public string? Note { get; private set; }
    /// <summary>اعتبار کیف پول بیمار (تومان) از استرداد یا شارژ.</summary>
    public decimal CreditBalance { get; private set; }
    /// <summary>گروه خونی (A+, O-, …) — در پروندهٔ ساخت‌یافته و هنگام فوریت.</summary>
    public string? BloodType { get; private set; }
    /// <summary>تماس اضطراری (نام/نسبت/شماره) — برای شرایط اورژانسی.</summary>
    public string? EmergencyContact { get; private set; }

    private Patient() { } // EF

    public static Patient Create(string? fullName, string? mobile, string? nationalCode,
        DateTime? birthDate, string? gender, string? note, DateTime nowUtc)
    {
        var patient = new Patient { CreatedAt = nowUtc };
        patient.UpdateProfile(fullName, nationalCode, birthDate, gender, note, nowUtc);
        patient.Mobile = NormalizeMobile(mobile);
        return patient;
    }

    /// <summary>ویرایش مشخصات؛ موبایل عمداً تغییرناپذیر است (کلید شناسایی).</summary>
    public void UpdateProfile(string? fullName, string? nationalCode, DateTime? birthDate,
        string? gender, string? note, DateTime nowUtc)
    {
        var name = (fullName ?? string.Empty).Trim();
        if (name.Length is < 3 or > FullNameMaxLength)
            throw new AppValidationException($"نام بیمار باید بین ۳ تا {FullNameMaxLength} کاراکتر باشد.");

        var code = (nationalCode ?? string.Empty).Trim();
        if (code.Length > 0 && (code.Length != NationalCodeLength || !code.All(char.IsDigit)))
            throw new AppValidationException("کد ملی باید ۱۰ رقم باشد.");

        var normalizedGender = (gender ?? string.Empty).Trim().ToLowerInvariant();
        if (normalizedGender.Length > 0 && normalizedGender is not ("male" or "female"))
            throw new AppValidationException("جنسیت فقط male یا female می‌تواند باشد.");

        FullName = name;
        NationalCode = code.Length == 0 ? null : code;
        BirthDate = birthDate;
        Gender = normalizedGender.Length == 0 ? null : normalizedGender;
        Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim()[..Math.Min(note.Trim().Length, NoteMaxLength)];
        UpdatedAt = nowUtc;
    }

    public void LinkUser(Guid userId, DateTime nowUtc)
    {
        if (userId == Guid.Empty)
            throw new AppValidationException("شناسهٔ کاربر نامعتبر است.");

        UserId = userId;
        UpdatedAt = nowUtc;
    }

    /// <summary>تنظیم/پاک‌کردن گروه خونی با مقدار معتبر (یا رشتهٔ خالی برای حذف).</summary>
    public void SetBloodType(string? bloodType, DateTime nowUtc)
    {
        var value = (bloodType ?? string.Empty).Trim().ToUpperInvariant();
        if (value.Length == 0)
        {
            BloodType = null;
            UpdatedAt = nowUtc;
            return;
        }
        if (value is not ("A+" or "A-" or "B+" or "B-" or "AB+" or "AB-" or "O+" or "O-"))
            throw new AppValidationException("گروه خونی معتبر نیست (مثلاً A+ یا O-).");
        BloodType = value;
        UpdatedAt = nowUtc;
    }

    /// <summary>ثبت/پاک‌کردن تماس اضطراری (حداکثر ۱۲۰ کاراکتر).</summary>
    public void SetEmergencyContact(string? value, DateTime nowUtc)
    {
        var trimmed = (value ?? string.Empty).Trim();
        if (trimmed.Length > 120)
            throw new AppValidationException("تماس اضطراری حداکثر ۱۲۰ کاراکتر است.");
        EmergencyContact = trimmed.Length == 0 ? null : trimmed;
        UpdatedAt = nowUtc;
    }

    public void AddCredit(decimal amount, DateTime nowUtc)
    {
        if (amount <= 0)
            throw new AppValidationException("مبلغ اعتبار باید مثبت باشد.");
        CreditBalance += amount;
        UpdatedAt = nowUtc;
    }

    public void UseCredit(decimal amount, DateTime nowUtc)
    {
        if (amount <= 0)
            throw new AppValidationException("مبلغ اعتبار باید مثبت باشد.");
        if (amount > CreditBalance)
            throw new AppValidationException("اعتبار بیمار کافی نیست.");
        CreditBalance -= amount;
        UpdatedAt = nowUtc;
    }

    /// <summary>شمارهٔ موبایل ایران: ۱۱ رقم و با ۰۹ شروع شود.</summary>
    public static string NormalizeMobile(string? mobile)
    {
        var value = (mobile ?? string.Empty).Trim()
            .Replace(" ", string.Empty).Replace("-", string.Empty);

        if (value.StartsWith("+98", StringComparison.Ordinal))
            value = "0" + value[3..];
        else if (value.StartsWith("0098", StringComparison.Ordinal))
            value = "0" + value[4..];

        if (value.Length != MobileLength || !value.All(char.IsDigit) || !value.StartsWith("09", StringComparison.Ordinal))
            throw new AppValidationException("شمارهٔ موبایل باید ۱۱ رقم و با ۰۹ شروع شود.");

        return value;
    }
}
