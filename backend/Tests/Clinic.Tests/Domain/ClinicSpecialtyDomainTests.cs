using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Entities;

namespace Clinic.Tests.Domain;

/// <summary>اعتبارسنجی موجودیت کاتالوگ تخصص (رگرسیون قالب کلید/عنوان).</summary>
public sealed class ClinicSpecialtyDomainTests
{
    private static readonly DateTime Now = new(2026, 12, 15, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Create_normalizes_key_to_lowercase_trim()
    {
        var specialty = Specialty.Create("  Derma ", "پوست", "dermatology", 3, Now);
        Assert.Equal("derma", specialty.Key);
        Assert.Equal("پوست", specialty.Title);
        Assert.True(specialty.IsActive);
    }

    [Theory]
    [InlineData("a")]          // خیلی کوتاه
    [InlineData("de rma")]     // فاصله
    [InlineData("درما")]        // غیرلاتین
    [InlineData("")]           // خالی
    public void Create_rejects_invalid_key(string key)
    {
        Assert.Throws<AppValidationException>(() => Specialty.Create(key, "عنوان معتبر", null, 1, Now));
    }

    [Fact]
    public void Create_rejects_short_title()
    {
        Assert.Throws<AppValidationException>(() => Specialty.Create("derma", "پ", null, 1, Now));
    }

    [Fact]
    public void SetActive_toggles_state()
    {
        var specialty = Specialty.Create("derma", "پوست", null, 1, Now);
        specialty.SetActive(false, Now);
        Assert.False(specialty.IsActive);
    }
}
