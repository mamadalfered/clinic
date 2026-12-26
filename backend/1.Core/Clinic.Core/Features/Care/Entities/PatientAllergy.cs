using Clinic.Core.Common;
using Clinic.Core.Exceptions;

namespace Clinic.Core.Features.Care.Entities;

/// <summary>
/// حساسیت/آلرژی ثبت‌شدهٔ بیمار. هنگام نسخه‌نویسی به‌عنوان هشدار بالینی
/// نمایش داده می‌شود (نه بلوک‌کننده؛ تصمیم نهایی با پزشک است).
/// </summary>
public sealed class PatientAllergy : BaseEntity
{
    public const int SubstanceMaxLength = 120;
    public const int NoteMaxLength = 500;

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid PatientId { get; private set; }
    public string Substance { get; private set; } = string.Empty;
    public string Severity { get; private set; } = AllergySeverities.Mild;
    public string? Note { get; private set; }

    private PatientAllergy() { } // EF

    public static PatientAllergy Create(Guid patientId, string? substance, string? severity,
        string? note, DateTime nowUtc)
    {
        if (patientId == Guid.Empty)
            throw new AppValidationException("بیمار نامعتبر است.");

        var name = (substance ?? string.Empty).Trim();
        if (name.Length is < 2 or > SubstanceMaxLength)
            throw new AppValidationException($"مادهٔ حساسیت‌زا باید بین ۲ تا {SubstanceMaxLength} کاراکتر باشد.");

        var sev = (severity ?? string.Empty).Trim().ToLowerInvariant();
        if (sev.Length == 0) sev = AllergySeverities.Mild;
        if (sev is not (AllergySeverities.Mild or AllergySeverities.Moderate or AllergySeverities.Severe))
            throw new AppValidationException("شدت فقط mild/moderate/severe می‌تواند باشد.");

        var trimmedNote = (note ?? string.Empty).Trim();
        return new PatientAllergy
        {
            PatientId = patientId,
            Substance = name,
            Severity = sev,
            Note = trimmedNote.Length == 0 ? null : trimmedNote[..Math.Min(trimmedNote.Length, NoteMaxLength)],
            CreatedAt = nowUtc,
        };
    }
}

public static class AllergySeverities
{
    public const string Mild = "mild";
    public const string Moderate = "moderate";
    public const string Severe = "severe";
}
