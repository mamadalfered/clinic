using Clinic.Core.Common;
using Clinic.Core.Exceptions;

namespace Clinic.Core.Features.Care.Entities;

/// <summary>یک ویزیت مراقبت دوران بارداری (معیارهای کلینیکی/سونو).</summary>
public sealed class PrenatalVisit : BaseEntity
{
    public const int NoteMaxLength = 500;

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid PregnancyId { get; private set; }
    public DateTime VisitDate { get; private set; }
    public int GestationalWeek { get; private set; }
    public decimal? FundalHeightCm { get; private set; }
    public int? FetalHeartBpm { get; private set; }
    public string? Note { get; private set; }

    private PrenatalVisit() { } // EF

    public static PrenatalVisit Create(Guid pregnancyId, DateTime visitDate, int gestationalWeek,
        decimal? fundalHeightCm, int? fetalHeartBpm, string? note, DateTime nowUtc)
    {
        if (pregnancyId == Guid.Empty)
            throw new AppValidationException("سابقهٔ بارداری نامعتبر است.");
        if (gestationalWeek is < 0 or > 45)
            throw new AppValidationException("هفتهٔ بارداری باید بین ۰ تا ۴۵ باشد.");
        if (fundalHeightCm is { } fh && (fh <= 0 || fh > 60))
            throw new AppValidationException("ارتفاع فوندوس نامعتبر است.");
        if (fetalHeartBpm is { } hr && (hr < 40 || hr > 220))
            throw new AppValidationException("ضربان جنین نامعتبر است.");

        var n = (note ?? string.Empty).Trim();
        return new PrenatalVisit
        {
            PregnancyId = pregnancyId,
            VisitDate = visitDate,
            GestationalWeek = gestationalWeek,
            FundalHeightCm = fundalHeightCm,
            FetalHeartBpm = fetalHeartBpm,
            Note = n.Length == 0 ? null : n[..Math.Min(n.Length, NoteMaxLength)],
            CreatedAt = nowUtc,
        };
    }
}
