using Clinic.Core.Common;
using Clinic.Core.Exceptions;

namespace Clinic.Core.Features.Care.Entities;

/// <summary>
/// یک ویزیت/مراجعهٔ بالینی. پروندهٔ ساخت‌یافته است (نه متن آزاد) تا گزارش و
/// هشدار (مثل آلرژی) ممکن شود. علائم حیاتی فیلد جدا دارند.
/// </summary>
public sealed class Encounter : BaseEntity
{
    public const int ComplaintMaxLength = 500;
    public const int TextMaxLength = 2000;

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid PatientId { get; private set; }
    public Guid DoctorId { get; private set; }
    public Guid? AppointmentId { get; private set; }
    public string ChiefComplaint { get; private set; } = string.Empty;
    public decimal? HeightCm { get; private set; }
    public decimal? WeightKg { get; private set; }
    public string? BloodPressure { get; private set; }
    public decimal? TemperatureC { get; private set; }
    public int? Pulse { get; private set; }
    public string? Examination { get; private set; }
    public string? Diagnosis { get; private set; }
    public string? IcdCode { get; private set; }
    public string? Plan { get; private set; }
    public DateTime? FollowUpDate { get; private set; }
    public Guid? CreatedByUserId { get; private set; }

    private Encounter() { } // EF

    public static Encounter Create(Guid patientId, Guid doctorId, Guid? appointmentId,
        string? chiefComplaint, decimal? heightCm, decimal? weightKg, string? bloodPressure,
        decimal? temperatureC, int? pulse, string? examination, string? diagnosis, string? icdCode,
        string? plan, DateTime? followUpDate, Guid? createdByUserId, DateTime nowUtc)
    {
        if (patientId == Guid.Empty || doctorId == Guid.Empty)
            throw new AppValidationException("بیمار یا پزشک ویزیت نامعتبر است.");

        var complaint = (chiefComplaint ?? string.Empty).Trim();
        if (complaint.Length is < 2 or > ComplaintMaxLength)
            throw new AppValidationException($"شکایت اصلی باید بین ۲ تا {ComplaintMaxLength} کاراکتر باشد.");

        if (heightCm is { } h && (h <= 0 || h > 270))
            throw new AppValidationException("قد باید بین ۰ تا ۲۷۰ سانتی‌متر باشد.");
        if (weightKg is { } w && (w <= 0 || w > 500))
            throw new AppValidationException("وزن باید بین ۰ تا ۵۰۰ کیلوگرم باشد.");
        if (temperatureC is { } t && (t < 25 || t > 45))
            throw new AppValidationException("دما باید بین ۲۵ تا ۴۵ درجه باشد.");
        if (pulse is { } p && (p <= 0 || p > 300))
            throw new AppValidationException("ضربان قلب نامعتبر است.");

        var bp = (bloodPressure ?? string.Empty).Trim();
        if (bp.Length > 15)
            throw new AppValidationException("فشار خون بیش از حد مجاز است.");

        return new Encounter
        {
            PatientId = patientId,
            DoctorId = doctorId,
            AppointmentId = appointmentId,
            ChiefComplaint = complaint,
            HeightCm = heightCm,
            WeightKg = weightKg,
            BloodPressure = bp.Length == 0 ? null : bp,
            TemperatureC = temperatureC,
            Pulse = pulse,
            Examination = Clamp(examination, TextMaxLength),
            Diagnosis = Clamp(diagnosis, TextMaxLength),
            IcdCode = Clamp(icdCode, 12),
            Plan = Clamp(plan, TextMaxLength),
            FollowUpDate = followUpDate,
            CreatedByUserId = createdByUserId,
            CreatedAt = nowUtc,
        };
    }

    public void SetFollowUp(DateTime? date, DateTime nowUtc)
    {
        FollowUpDate = date;
        UpdatedAt = nowUtc;
    }

    private static string? Clamp(string? value, int max)
    {
        var trimmed = (value ?? string.Empty).Trim();
        if (trimmed.Length == 0) return null;
        return trimmed.Length > max ? trimmed[..max] : trimmed;
    }
}
