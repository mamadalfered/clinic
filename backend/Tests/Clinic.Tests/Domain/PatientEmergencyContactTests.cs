using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Exceptions;

namespace Clinic.Tests.Domain;

/// <summary>دامنهٔ تماس اضطراری بیمار (قفل رگرسیون).</summary>
public sealed class PatientEmergencyContactTests
{
    private static readonly DateTime Now = new(2026, 12, 15, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Set_and_clear_emergency_contact()
    {
        var patient = Patient.Create("سارا", "09120001234", null, null, null, null, Now);
        patient.SetEmergencyContact("پدر: 09120000000", Now);
        Assert.Equal("پدر: 09120000000", patient.EmergencyContact);
        patient.SetEmergencyContact("   ", Now);
        Assert.Null(patient.EmergencyContact);
    }

    [Fact]
    public void Rejects_too_long_value()
    {
        var patient = Patient.Create("سارا", "09120001235", null, null, null, null, Now);
        Assert.Throws<AppValidationException>(() => patient.SetEmergencyContact(new string('x', 121), Now));
    }
}
