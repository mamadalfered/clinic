using Clinic.Core.Common;
using Clinic.Core.Exceptions;

namespace Clinic.Core.Features.Care.Entities;

/// <summary>
/// بیماری مزمن/زمینهٔ بیمار (دیابت، فشار، آسم و…). در خلاصهٔ بالینی و هنگام
/// ویزیت به پزشک نشان داده می‌شود.
/// </summary>
public sealed class PatientCondition : BaseEntity
{
    public const int NameMaxLength = 120;
    public const int NoteMaxLength = 500;

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid PatientId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public DateTime? SinceDate { get; private set; }
    public bool IsActive { get; private set; } = true;
    public string? Note { get; private set; }

    private PatientCondition() { } // EF

    public static PatientCondition Create(Guid patientId, string? name, DateTime? sinceDate,
        string? note, DateTime nowUtc)
    {
        if (patientId == Guid.Empty)
            throw new AppValidationException("بیمار نامعتبر است.");

        var title = (name ?? string.Empty).Trim();
        if (title.Length is < 2 or > NameMaxLength)
            throw new AppValidationException($"نام بیماری باید بین ۲ تا {NameMaxLength} کاراکتر باشد.");

        if (sinceDate is { } since && since > nowUtc)
            throw new AppValidationException("تاریخ شروع نمی‌تواند در آینده باشد.");

        var trimmedNote = (note ?? string.Empty).Trim();
        return new PatientCondition
        {
            PatientId = patientId,
            Name = title,
            SinceDate = sinceDate,
            IsActive = true,
            Note = trimmedNote.Length == 0 ? null : trimmedNote[..Math.Min(trimmedNote.Length, NoteMaxLength)],
            CreatedAt = nowUtc,
        };
    }

    public void SetActive(bool active, DateTime nowUtc)
    {
        IsActive = active;
        UpdatedAt = nowUtc;
    }
}
