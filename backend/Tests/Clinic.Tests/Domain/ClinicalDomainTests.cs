using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Entities;

namespace Clinic.Tests.Domain;

/// <summary>قواعد دامنهٔ بالینی: اعتبار ویزیت و نسخه.</summary>
public class ClinicalDomainTests
{
    private static readonly DateTime Now = new(2026, 12, 13, 9, 0, 0, DateTimeKind.Utc);

    private static Encounter ValidEncounter() => Encounter.Create(Guid.NewGuid(), Guid.NewGuid(),
        null, "سردرد", 170, 70, "120/80", 37.2m, 80, "معاینه نرمال", "میگرن", "G43", "مسکن",
        null, null, Now);

    [Fact]
    public void Encounter_RejectsEmptyComplaint() =>
        Assert.Throws<AppValidationException>(() =>
            Encounter.Create(Guid.NewGuid(), Guid.NewGuid(), null, "  ", null, null, null, null,
                null, null, null, null, null, null, null, Now));

    [Fact]
    public void Encounter_RejectsInvalidTemperature() =>
        Assert.Throws<AppValidationException>(() =>
            Encounter.Create(Guid.NewGuid(), Guid.NewGuid(), null, "تب", null, null, null, 60m,
                null, null, null, null, null, null, null, Now));

    [Fact]
    public void Encounter_AcceptsValidVitals()
    {
        var encounter = ValidEncounter();
        Assert.Equal("سردرد", encounter.ChiefComplaint);
        Assert.Equal(80, encounter.Pulse);
    }

    [Fact]
    public void Prescription_RejectsNoItems() =>
        Assert.Throws<AppValidationException>(() =>
            Prescription.Create(Guid.NewGuid(), Guid.NewGuid(), null, Array.Empty<PrescriptionItemInput>(), Now));

    [Fact]
    public void Prescription_RejectsEmptyDrugName() =>
        Assert.Throws<AppValidationException>(() =>
            Prescription.Create(Guid.NewGuid(), Guid.NewGuid(), null,
                new[] { new PrescriptionItemInput("", "500mg", "روزی دو بار", 5, null, 0) }, Now));

    [Fact]
    public void Prescription_RejectsBadDuration() =>
        Assert.Throws<AppValidationException>(() =>
            Prescription.Create(Guid.NewGuid(), Guid.NewGuid(), null,
                new[] { new PrescriptionItemInput("استامینوفن", "500mg", "روزی دو بار", 0, null, 0) }, Now));

    [Fact]
    public void Prescription_CreatesItems()
    {
        var prescription = Prescription.Create(Guid.NewGuid(), Guid.NewGuid(), "بعد از غذا",
            new[]
            {
                new PrescriptionItemInput("استامینوفن", "500mg", "در صورت نیاز", 3, "هر ۶ ساعت", 0),
                new PrescriptionItemInput("ایبوپروفن", "400mg", "روزی سه بار", 5, "با غذا", 0),
            }, Now);

        Assert.Equal(2, prescription.Items.Count);
        Assert.Equal("استامینوفن", prescription.Items[0].DrugName);
    }
}
