using Clinic.Core.Common;
using Clinic.Core.Exceptions;

namespace Clinic.Core.Features.Care.Entities;

/// <summary>
/// خدمت قابل رزرو (ویزیت، جرم‌گیری، سونوگرافی، معاینهٔ بارداری…).
///
/// <para>
/// ⚠️ مدت خدمت پایهٔ محاسبهٔ پایان نوبت است؛ اگر خدمت عوض شود، نوبت‌های
/// ثبت‌شده تغییر نمی‌کنند (زمانشان جدا ذخیره شده) و تاریخچه دست‌نخورده می‌ماند.
/// </para>
/// </summary>
public sealed class ClinicService : BaseEntity
{
    public const int NameMaxLength = 150;
    public const int DurationMinMinutes = 5;
    public const int DurationMaxMinutes = 240;

    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Name { get; private set; } = string.Empty;
    public string? Specialty { get; private set; }
    public int DurationMinutes { get; private set; } = 15;
    public decimal Price { get; private set; }
    public decimal DepositAmount { get; private set; }
    public bool IsActive { get; private set; } = true;

    private ClinicService() { } // EF

    public static ClinicService Create(string? name, string? specialty, int durationMinutes,
        decimal price, decimal depositAmount, DateTime nowUtc)
    {
        var service = new ClinicService { CreatedAt = nowUtc };
        service.Update(name, specialty, durationMinutes, price, depositAmount, nowUtc);
        return service;
    }

    public void Update(string? name, string? specialty, int durationMinutes, decimal price,
        decimal depositAmount, DateTime nowUtc)
    {
        var normalizedName = (name ?? string.Empty).Trim();
        if (normalizedName.Length is < 2 or > NameMaxLength)
            throw new AppValidationException($"نام خدمت باید بین ۲ تا {NameMaxLength} کاراکتر باشد.");

        if (durationMinutes is < DurationMinMinutes or > DurationMaxMinutes)
            throw new AppValidationException(
                $"مدت خدمت باید بین {DurationMinMinutes} تا {DurationMaxMinutes} دقیقه باشد.");

        if (price < 0)
            throw new AppValidationException("قیمت خدمت نمی‌تواند منفی باشد.");

        if (depositAmount < 0 || depositAmount > price)
            throw new AppValidationException("بیعانه نمی‌تواند منفی یا بیشتر از قیمت باشد.");

        var normalizedSpecialty = (specialty ?? string.Empty).Trim().ToLowerInvariant();
        if (normalizedSpecialty.Length > 0 && !CareSpecialties.IsValidKeyFormat(normalizedSpecialty))
            throw new AppValidationException("تخصص خدمت نامعتبر است.");

        Name = normalizedName;
        Specialty = normalizedSpecialty.Length == 0 ? null : normalizedSpecialty;
        DurationMinutes = durationMinutes;
        Price = price;
        DepositAmount = depositAmount;
        UpdatedAt = nowUtc;
    }

    public void SetActive(bool isActive, DateTime nowUtc)
    {
        IsActive = isActive;
        UpdatedAt = nowUtc;
    }
}
