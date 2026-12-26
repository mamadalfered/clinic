using Clinic.Core.Common;
using Clinic.Core.Exceptions;

namespace Clinic.Core.Features.Care.Entities;

/// <summary>
/// سابقهٔ بارداری بیمار. تاریخ LMP و EDD (تخمین زایمان) با هم سازگار باید باشند
/// و هفتهٔ بارداری در محدودهٔ فیزیولوژیک بماند.
/// </summary>
public sealed class PregnancyRecord : BaseEntity
{
    public const int NoteMaxLength = 500;

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid PatientId { get; private set; }
    public Guid DoctorId { get; private set; }
    public DateTime? LmpDate { get; private set; }
    public DateTime Edd { get; private set; }
    public string Status { get; private set; } = PregnancyStatuses.Active;
    public string? Note { get; private set; }

    private PregnancyRecord() { } // EF

    public static PregnancyRecord Create(Guid patientId, Guid doctorId, DateTime? lmpDate,
        DateTime? edd, string? note, DateTime nowUtc)
    {
        if (patientId == Guid.Empty || doctorId == Guid.Empty)
            throw new AppValidationException("بیمار یا پزشک نامعتبر است.");

        var due = edd ?? (lmpDate is { } lmp ? lmp.AddDays(280) : default);
        if (due == default)
            throw new AppValidationException("تاریخ LMP یا تخمین زایمان لازم است.");

        if (lmpDate is { } lmp2 && due < lmp2)
            throw new AppValidationException("تاریخ زایمان نمی‌تواند قبل از LMP باشد.");

        var n = (note ?? string.Empty).Trim();
        return new PregnancyRecord
        {
            PatientId = patientId,
            DoctorId = doctorId,
            LmpDate = lmpDate,
            Edd = due,
            Status = PregnancyStatuses.Active,
            Note = n.Length == 0 ? null : n[..Math.Min(n.Length, NoteMaxLength)],
            CreatedAt = nowUtc,
        };
    }

    public void SetStatus(string? status, DateTime nowUtc)
    {
        var value = (status ?? string.Empty).Trim().ToLowerInvariant();
        if (value is not (PregnancyStatuses.Active or PregnancyStatuses.Delivered or PregnancyStatuses.Closed))
            throw new AppValidationException("وضعیت بارداری نامعتبر است.");
        Status = value;
        UpdatedAt = nowUtc;
    }
}

public static class PregnancyStatuses
{
    public const string Active = "active";
    public const string Delivered = "delivered";
    public const string Closed = "closed";
}
