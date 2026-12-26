using Clinic.Core.Common;
using Clinic.Core.Exceptions;

namespace Clinic.Core.Features.Care.Entities;

/// <summary>
/// یک رکورد دندون‌نگاری روی یک ویزیت. شمارهٔ دندان به سیستم دائمی ۱..۳۲ است و
/// یافته باید از فهرست مجاز باشد تا چارت قابل‌گزارش بماند.
/// </summary>
public sealed class DentalChartEntry : BaseEntity
{
    public const int NoteMaxLength = 300;
    public const int MinTooth = 1;
    public const int MaxTooth = 32;

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid EncounterId { get; private set; }
    public int ToothNumber { get; private set; }
    public string Finding { get; private set; } = DentalFindings.Healthy;
    public string? Surface { get; private set; }
    public string? Note { get; private set; }

    private DentalChartEntry() { } // EF

    public static DentalChartEntry Create(Guid encounterId, int toothNumber, string? finding,
        string? surface, string? note, DateTime nowUtc)
    {
        if (encounterId == Guid.Empty)
            throw new AppValidationException("ویزیت نامعتبر است.");
        if (toothNumber < MinTooth || toothNumber > MaxTooth)
            throw new AppValidationException($"شمارهٔ دندان باید بین {MinTooth} تا {MaxTooth} باشد.");

        var normalizedFinding = (finding ?? string.Empty).Trim().ToLowerInvariant();
        if (normalizedFinding.Length == 0) normalizedFinding = DentalFindings.Healthy;
        if (normalizedFinding is not (DentalFindings.Healthy or DentalFindings.Caries
                or DentalFindings.Filling or DentalFindings.Crown or DentalFindings.RootCanal
                or DentalFindings.Missing or DentalFindings.Extraction))
            throw new AppValidationException("یافتهٔ دندان نامعتبر است.");

        var surf = (surface ?? string.Empty).Trim().ToUpperInvariant();
        if (surf.Length > 0 && surf is not ("M" or "O" or "D" or "L" or "B" or "I" or "OC" or "MOD"))
            throw new AppValidationException("سطح دندان نامعتبر است (M/O/D/L/B/I/OC/MOD).");

        var n = (note ?? string.Empty).Trim();
        return new DentalChartEntry
        {
            EncounterId = encounterId,
            ToothNumber = toothNumber,
            Finding = normalizedFinding,
            Surface = surf.Length == 0 ? null : surf,
            Note = n.Length == 0 ? null : n[..Math.Min(n.Length, NoteMaxLength)],
            CreatedAt = nowUtc,
        };
    }
}

public static class DentalFindings
{
    public const string Healthy = "healthy";
    public const string Caries = "caries";
    public const string Filling = "filling";
    public const string Crown = "crown";
    public const string RootCanal = "rootCanal";
    public const string Missing = "missing";
    public const string Extraction = "extraction";
}
