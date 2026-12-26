using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Exceptions;

namespace Clinic.Tests.Domain;

/// <summary>اعتبارسنجی موجودیت‌های پروندهٔ ساخت‌یافته — قفل رفتار در برابر رگرسیون.</summary>
public sealed class PatientRecordDomainTests
{
    private static readonly DateTime Now = new(2026, 12, 14, 6, 0, 0, DateTimeKind.Utc);
    private static readonly Guid PatientId = Guid.NewGuid();

    [Fact]
    public void Allergy_defaults_to_mild_and_normalizes()
    {
        var allergy = PatientAllergy.Create(PatientId, "  پنی‌سیلین  ", null, "بثورات", Now);
        Assert.Equal("پنی‌سیلین", allergy.Substance);
        Assert.Equal(AllergySeverities.Mild, allergy.Severity);
    }

    [Fact]
    public void Allergy_rejects_short_substance_and_bad_severity()
    {
        Assert.Throws<AppValidationException>(() => PatientAllergy.Create(PatientId, "ا", "mild", null, Now));
        Assert.Throws<AppValidationException>(() => PatientAllergy.Create(PatientId, "لاکتوز", "fatal", null, Now));
    }

    [Fact]
    public void Condition_rejects_future_since_date()
    {
        var future = Now.AddDays(5);
        Assert.Throws<AppValidationException>(() => PatientCondition.Create(PatientId, "دیابت", future, null, Now));
        var ok = PatientCondition.Create(PatientId, "دیابت", Now.AddDays(-365), null, Now);
        Assert.True(ok.IsActive);
    }

    [Fact]
    public void Family_history_requires_both_fields()
    {
        Assert.Throws<AppValidationException>(() => PatientFamilyHistory.Create(PatientId, "پدر", "", Now));
        var h = PatientFamilyHistory.Create(PatientId, "پدر", "فشار خون", Now);
        Assert.Equal("پدر", h.Relation);
    }

    [Fact]
    public void Attachment_defaults_kind_and_rejects_unknown()
    {
        var media = Guid.NewGuid();
        var a = PatientAttachment.Create(PatientId, media, null, null, "آزمایش خون", Now);
        Assert.Equal(AttachmentKinds.Other, a.Kind);
        Assert.Throws<AppValidationException>(() => PatientAttachment.Create(PatientId, media, "xray", null, null, Now));
        Assert.Throws<AppValidationException>(() => PatientAttachment.Create(PatientId, Guid.Empty, "lab", null, null, Now));
    }

    [Theory]
    [InlineData("A+")]
    [InlineData("O-")]
    [InlineData("ab+")]
    public void BloodType_accepts_valid(string value)
    {
        var patient = Patient.Create("علی test", "09120002222", null, null, null, null, Now);
        patient.SetBloodType(value, Now);
        Assert.Equal(value.ToUpperInvariant(), patient.BloodType);
    }

    [Fact]
    public void BloodType_rejects_invalid_and_clears_on_empty()
    {
        var patient = Patient.Create("علی test", "09120002223", null, null, null, null, Now);
        Assert.Throws<AppValidationException>(() => patient.SetBloodType("Z+", Now));
        patient.SetBloodType("B-", Now);
        patient.SetBloodType("   ", Now);
        Assert.Null(patient.BloodType);
    }
}
