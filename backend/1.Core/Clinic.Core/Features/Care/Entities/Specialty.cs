using Clinic.Core.Common;
using Clinic.Core.Exceptions;

namespace Clinic.Core.Features.Care.Entities;

/// <summary>
/// تخصص قابل‌مدیریت کلینیک (جایگزین کاتالوگ ثابت <see cref="CareSpecialties"/>).
///
/// <para>
/// ⚠️ <see cref="Key"/> همان رشته‌ای است که روی <c>Doctor.Specialty</c> و
/// <c>ClinicService.Specialty</c> ذخیره می‌شود؛ پس تغییر/حذف آن باید با احتیاط
/// باشد (حذف تخصصِ در حال استفاده رد می‌شود و باید غیرفعال شود).
/// </para>
/// </summary>
public sealed class Specialty : BaseEntity
{
    public const int KeyMaxLength = 50;
    public const int TitleMaxLength = 80;

    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Key { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public string? Icon { get; private set; }
    public int SortOrder { get; private set; }
    public bool IsActive { get; private set; } = true;

    private Specialty() { } // EF

    public static Specialty Create(string? key, string? title, string? icon, int sortOrder, DateTime nowUtc)
    {
        var specialty = new Specialty { CreatedAt = nowUtc };
        specialty.ApplyKey(key);
        specialty.ApplyTitle(title);
        specialty.Icon = NormalizeIcon(icon);
        specialty.SortOrder = sortOrder;
        return specialty;
    }

    public void Update(string? title, string? icon, int sortOrder, DateTime nowUtc)
    {
        ApplyTitle(title);
        Icon = NormalizeIcon(icon);
        SortOrder = sortOrder;
        UpdatedAt = nowUtc;
    }

    public void SetActive(bool isActive, DateTime nowUtc)
    {
        IsActive = isActive;
        UpdatedAt = nowUtc;
    }

    private void ApplyKey(string? key)
    {
        var normalized = (key ?? string.Empty).Trim().ToLowerInvariant();
        if (normalized.Length is < 2 or > KeyMaxLength)
            throw new AppValidationException($"کلید تخصص باید بین ۲ تا {KeyMaxLength} کاراکتر باشد.");

        foreach (var ch in normalized)
        {
            var ok = char.IsAsciiLetterOrDigit(ch) || ch is '_' or '-';
            if (!ok)
                throw new AppValidationException("کلید تخصص فقط حروف/عدد/خط‌زیرین/خط تیره مجاز است.");
        }

        Key = normalized;
    }

    private void ApplyTitle(string? title)
    {
        var normalized = (title ?? string.Empty).Trim();
        if (normalized.Length is < 2 or > TitleMaxLength)
            throw new AppValidationException($"عنوان تخصص باید بین ۲ تا {TitleMaxLength} کاراکتر باشد.");
        Title = normalized;
    }

    private static string? NormalizeIcon(string? icon)
    {
        var normalized = (icon ?? string.Empty).Trim();
        return normalized.Length == 0 ? null : normalized;
    }
}
