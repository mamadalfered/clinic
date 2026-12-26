using Clinic.Core.Common;
using Clinic.Core.Common.Localization;

namespace Clinic.Core.Features.Auth.Entities;

/// <summary>وضعیت درخواست تغییر حساس.</summary>
public static class SensitiveChangeStatuses
{
    public const string Pending = "pending";
    public const string Approved = "approved";
    public const string Rejected = "rejected";

    public static readonly IReadOnlyCollection<string> All = new[] { Pending, Approved, Rejected };
}

/// <summary>
/// فیلدهایی که تغییرشان در نقش‌های سازمانی نیازمند تأیید سوپرادمین است
/// (مستند دامنه: «تغییرات پروفایل شرکت باید تأیید شود»).
/// </summary>
public static class SensitiveChangeFields
{
    public const string FullName = "fullName";
    public const string Mobile = "mobile";
    public const string OrganizationName = "organizationName";
    public const string NationalCode = "nationalCode";
    public const string LicenseNumber = "licenseNumber";

    public static readonly IReadOnlyCollection<string> All = new[]
    {
        FullName, Mobile, OrganizationName, NationalCode, LicenseNumber,
    };
}

/// <summary>
/// درخواست تغییر فیلد حساس — به‌جای اعمال فوری، در صف تأیید می‌نشیند.
///
/// <para>
/// ⚠️ مقدار قبلی و جدید هر دو ذخیره می‌شوند (بدون دادهٔ فوق‌حساس خام) تا
/// بازبین بتواند تصمیم بگیرد و حسابرسی «چه چیزی به چه چیزی تغییر می‌کرد»
/// داشته باشد.
/// </para>
/// </summary>
public sealed class SensitiveChangeRequest : BaseEntity
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid OwnerId { get; private set; }
    public string FieldKey { get; private set; } = string.Empty;
    public string? OldValue { get; private set; }
    public string NewValue { get; private set; } = string.Empty;
    public string Status { get; private set; } = SensitiveChangeStatuses.Pending;
    public Guid? ReviewerId { get; private set; }
    public DateTime? ReviewedAt { get; private set; }
    public string? Note { get; private set; }

    private SensitiveChangeRequest() { } // EF

    public static SensitiveChangeRequest Create(Guid ownerId, string? fieldKey, string? oldValue,
        string? newValue, DateTime nowUtc)
    {
        if (ownerId == Guid.Empty)
            throw new Exceptions.AppValidationException(UserMessages.Get("auth.sensitiveOwnerInvalid"));

        var key = (fieldKey ?? string.Empty).Trim();
        if (!SensitiveChangeFields.All.Contains(key))
            throw new Exceptions.AppValidationException(UserMessages.Get("auth.sensitiveFieldNotAllowed"));

        var value = (newValue ?? string.Empty).Trim();
        if (value.Length == 0)
            throw new Exceptions.AppValidationException(UserMessages.Get("auth.validation.newValueRequired"));
        if (value.Length > 500)
            throw new Exceptions.AppValidationException(UserMessages.Get("auth.validation.newValueMaxLength"));

        return new SensitiveChangeRequest
        {
            OwnerId = ownerId,
            FieldKey = key,
            OldValue = string.IsNullOrWhiteSpace(oldValue) ? null : oldValue.Trim(),
            NewValue = value,
            Status = SensitiveChangeStatuses.Pending,
            CreatedAt = nowUtc,
        };
    }

    public void Approve(Guid reviewerId, DateTime nowUtc, string? note = null)
    {
        if (Status != SensitiveChangeStatuses.Pending)
            throw new Exceptions.DomainException(UserMessages.Get("auth.sensitiveAlreadyReviewed"));

        Status = SensitiveChangeStatuses.Approved;
        ReviewerId = reviewerId;
        ReviewedAt = nowUtc;
        Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        UpdatedAt = nowUtc;
    }

    public void Reject(Guid reviewerId, string? note, DateTime nowUtc)
    {
        if (Status != SensitiveChangeStatuses.Pending)
            throw new Exceptions.DomainException(UserMessages.Get("auth.sensitiveAlreadyReviewed"));

        Status = SensitiveChangeStatuses.Rejected;
        ReviewerId = reviewerId;
        ReviewedAt = nowUtc;
        Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        UpdatedAt = nowUtc;
    }
}
