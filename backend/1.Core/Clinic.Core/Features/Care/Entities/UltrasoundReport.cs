using Clinic.Core.Common;
using Clinic.Core.Exceptions;

namespace Clinic.Core.Features.Care.Entities;

/// <summary>گزارش سونوگرافی/تصویربرداری ساخت‌یافته برای بیمار (و اختیاری به ویزیت).</summary>
public sealed class UltrasoundReport : BaseEntity
{
    public const int RegionMaxLength = 80;
    public const int TextMaxLength = 2000;

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid PatientId { get; private set; }
    public Guid? EncounterId { get; private set; }
    public string Region { get; private set; } = string.Empty;
    public string Findings { get; private set; } = string.Empty;
    public string? Impression { get; private set; }
    public DateTime ExaminedAt { get; private set; }

    private UltrasoundReport() { } // EF

    public static UltrasoundReport Create(Guid patientId, Guid? encounterId, string? region,
        string? findings, string? impression, DateTime examinedAt, DateTime nowUtc)
    {
        if (patientId == Guid.Empty)
            throw new AppValidationException("بیمار نامعتبر است.");

        var reg = (region ?? string.Empty).Trim();
        if (reg.Length is < 2 or > RegionMaxLength)
            throw new AppValidationException("ناحیهٔ سونوگرافی الزامی است.");

        var fnd = (findings ?? string.Empty).Trim();
        if (fnd.Length < 2)
            throw new AppValidationException("یافته‌ها را وارد کنید.");

        var imp = (impression ?? string.Empty).Trim();
        return new UltrasoundReport
        {
            PatientId = patientId,
            EncounterId = encounterId,
            Region = reg,
            Findings = fnd[..Math.Min(fnd.Length, TextMaxLength)],
            Impression = imp.Length == 0 ? null : imp[..Math.Min(imp.Length, TextMaxLength)],
            ExaminedAt = examinedAt,
            CreatedAt = nowUtc,
        };
    }
}
