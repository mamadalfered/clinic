using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Entities;

namespace Clinic.Tests.Domain;

/// <summary>اعتبارسنجی دامنهٔ ماژول‌های تخصصی: دندون‌نگاری، بارداری و سونوگرافی.</summary>
public sealed class SpecialtyDomainTests
{
    private static readonly Guid EncounterId = Guid.NewGuid();
    private static readonly Guid PatientId = Guid.NewGuid();
    private static readonly Guid DoctorId = Guid.NewGuid();
    private static readonly DateTime Now = new(2026, 12, 15, 8, 0, 0, DateTimeKind.Utc);

    // ---------- دندون‌نگاری ----------
    [Fact]
    public void Dental_defaults_to_healthy_when_finding_empty()
    {
        var entry = DentalChartEntry.Create(EncounterId, 11, null, null, null, Now);
        Assert.Equal(DentalFindings.Healthy, entry.Finding);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(33)]
    [InlineData(-1)]
    public void Dental_rejects_out_of_range_tooth(int tooth)
    {
        Assert.Throws<AppValidationException>(() =>
            DentalChartEntry.Create(EncounterId, tooth, "caries", null, null, Now));
    }

    [Fact]
    public void Dental_rejects_invalid_finding()
    {
        Assert.Throws<AppValidationException>(() =>
            DentalChartEntry.Create(EncounterId, 8, "not_a_finding", null, null, Now));
    }

    [Fact]
    public void Dental_rejects_invalid_surface()
    {
        Assert.Throws<AppValidationException>(() =>
            DentalChartEntry.Create(EncounterId, 8, "caries", "ZZ", null, Now));
    }

    // ---------- بارداری ----------
    [Fact]
    public void Pregnancy_requires_patient_or_doctor()
    {
        Assert.Throws<AppValidationException>(() =>
            PregnancyRecord.Create(Guid.Empty, DoctorId, null, Now.AddDays(280), null, Now));
    }

    [Fact]
    public void Pregnancy_derives_edd_from_lmp()
    {
        var lmp = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var record = PregnancyRecord.Create(PatientId, DoctorId, lmp, null, null, Now);
        Assert.Equal(lmp.AddDays(280), record.Edd);
    }

    [Fact]
    public void Pregnancy_rejects_edd_before_lmp()
    {
        var lmp = new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc);
        var edd = new DateTime(2026, 5, 1, 0, 0, 0, DateTimeKind.Utc);
        Assert.Throws<AppValidationException>(() =>
            PregnancyRecord.Create(PatientId, DoctorId, lmp, edd, null, Now));
    }

    [Fact]
    public void Pregnancy_rejects_invalid_status()
    {
        var record = PregnancyRecord.Create(PatientId, DoctorId, null, Now.AddDays(200), null, Now);
        Assert.Throws<AppValidationException>(() => record.SetStatus("broken", Now));
    }

    // ---------- سونوگرافی ----------
    [Fact]
    public void Ultrasound_requires_region_and_findings()
    {
        Assert.Throws<AppValidationException>(() =>
            UltrasoundReport.Create(PatientId, null, "", "یافته", null, Now, Now));
        Assert.Throws<AppValidationException>(() =>
            UltrasoundReport.Create(PatientId, null, "شکم", "", null, Now, Now));
    }

    [Fact]
    public void Ultrasound_truncates_long_text()
    {
        var longFindings = new string('x', 3000);
        var report = UltrasoundReport.Create(PatientId, null, "شکم", longFindings, null, Now, Now);
        Assert.Equal(UltrasoundReport.TextMaxLength, report.Findings.Length);
    }

    // ---------- ویزیت مراقبت بارداری ----------
    [Theory]
    [InlineData(-1)]
    [InlineData(46)]
    public void Prenatal_rejects_out_of_range_week(int week)
    {
        Assert.Throws<AppValidationException>(() =>
            PrenatalVisit.Create(EncounterId, Now, week, null, null, null, Now));
    }

    [Theory]
    [InlineData(39)]
    [InlineData(221)]
    public void Prenatal_rejects_out_of_range_fetal_heart(int bpm)
    {
        Assert.Throws<AppValidationException>(() =>
            PrenatalVisit.Create(EncounterId, Now, 20, null, bpm, null, Now));
    }

    [Fact]
    public void Prenatal_rejects_invalid_fundal_height()
    {
        Assert.Throws<AppValidationException>(() =>
            PrenatalVisit.Create(EncounterId, Now, 20, 70m, 150, null, Now));
    }

    [Fact]
    public void Prenatal_accepts_valid_measures()
    {
        var visit = PrenatalVisit.Create(EncounterId, Now, 28, 28m, 140, "نرمال", Now);
        Assert.Equal(28, visit.GestationalWeek);
        Assert.Equal(28m, visit.FundalHeightCm);
    }
}
