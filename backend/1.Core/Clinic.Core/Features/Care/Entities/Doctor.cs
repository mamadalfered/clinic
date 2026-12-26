using Clinic.Core.Common;
using Clinic.Core.Exceptions;

namespace Clinic.Core.Features.Care.Entities;

/// <summary>تخصص‌های کلینیک — رشتهٔ ثابت، نه متن آزاد (گزارش و فیلتر به آن تکیه دارد).</summary>
public static class CareSpecialties
{
    public const string Dentistry = "dentistry";
    public const string Gynecology = "gynecology";
    public const string GeneralPractitioner = "general";
    public const string Ultrasound = "ultrasound";

    public static readonly IReadOnlyCollection<string> All = new[]
    {
        Dentistry, Gynecology, GeneralPractitioner, Ultrasound,
    };

    public static bool IsValid(string? value) =>
        value is not null && All.Contains(value, StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// بررسی قالب کلید تخصص (نه عضویت در فهرست ثابت). وجود واقعی تخصص در دیتابیس
    /// در لایهٔ UseCase سنجیده می‌شود تا تخصص‌های اضافه‌شدهٔ مدیر هم مجاز باشند.
    /// </summary>
    public static bool IsValidKeyFormat(string? value) =>
        value is { Length: >= 2 and <= Specialty.KeyMaxLength };
}

/// <summary>
/// پزشک کلینیک (و در فاز بعد، پرستار/پرسنل با همان جدول و نقش متفاوت).
///
/// <para>
/// ⚠️ این موجودیت «پروفایل پزشک» است؛ حساب ورودش جداست. اگر
/// <see cref="UserId"/> پر شود، پزشک می‌تواند وارد پنل شود؛ خالی بودنش یعنی
/// پزشک هنوز حساب ورود ندارد (پزشک تازه‌استخدام).
/// </para>
/// </summary>
public sealed class Doctor : BaseEntity
{
    public const int FullNameMaxLength = 150;

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid? UserId { get; private set; }
    public string FullName { get; private set; } = string.Empty;
    public string Specialty { get; private set; } = CareSpecialties.GeneralPractitioner;
    public string? Mobile { get; private set; }
    public string? MedicalCode { get; private set; }
    public decimal VisitFee { get; private set; }
    public bool IsActive { get; private set; } = true;
    public string? Note { get; private set; }

    private Doctor() { } // EF

    public static Doctor Create(string? fullName, string? specialty, string? mobile,
        string? medicalCode, decimal visitFee, string? note, DateTime nowUtc)
    {
        var name = (fullName ?? string.Empty).Trim();
        if (name.Length is < 3 or > FullNameMaxLength)
            throw new AppValidationException($"نام پزشک باید بین ۳ تا {FullNameMaxLength} کاراکتر باشد.");

        var normalizedSpecialty = (specialty ?? string.Empty).Trim().ToLowerInvariant();
        if (!CareSpecialties.IsValidKeyFormat(normalizedSpecialty))
            throw new AppValidationException("تخصص پزشک نامعتبر است.");

        if (visitFee < 0)
            throw new AppValidationException("هزینهٔ ویزیت نمی‌تواند منفی باشد.");

        return new Doctor
        {
            FullName = name,
            Specialty = normalizedSpecialty,
            Mobile = string.IsNullOrWhiteSpace(mobile) ? null : Patient.NormalizeMobile(mobile),
            MedicalCode = string.IsNullOrWhiteSpace(medicalCode) ? null : medicalCode.Trim(),
            VisitFee = visitFee,
            Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
            CreatedAt = nowUtc,
        };
    }

    public void Update(string? fullName, string? specialty, string? mobile, string? medicalCode,
        decimal visitFee, string? note, DateTime nowUtc)
    {
        var name = (fullName ?? string.Empty).Trim();
        if (name.Length is < 3 or > FullNameMaxLength)
            throw new AppValidationException($"نام پزشک باید بین ۳ تا {FullNameMaxLength} کاراکتر باشد.");

        var normalizedSpecialty = (specialty ?? string.Empty).Trim().ToLowerInvariant();
        if (!CareSpecialties.IsValidKeyFormat(normalizedSpecialty))
            throw new AppValidationException("تخصص پزشک نامعتبر است.");

        if (visitFee < 0)
            throw new AppValidationException("هزینهٔ ویزیت نمی‌تواند منفی باشد.");

        FullName = name;
        Specialty = normalizedSpecialty;
        Mobile = string.IsNullOrWhiteSpace(mobile) ? null : Patient.NormalizeMobile(mobile);
        MedicalCode = string.IsNullOrWhiteSpace(medicalCode) ? null : medicalCode.Trim();
        VisitFee = visitFee;
        Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        UpdatedAt = nowUtc;
    }

    public void SetActive(bool isActive, DateTime nowUtc)
    {
        IsActive = isActive;
        UpdatedAt = nowUtc;
    }

    public void LinkUser(Guid userId, DateTime nowUtc)
    {
        if (userId == Guid.Empty)
            throw new AppValidationException("شناسهٔ کاربر نامعتبر است.");

        UserId = userId;
        UpdatedAt = nowUtc;
    }
}
