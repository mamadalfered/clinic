using Clinic.Core.Common;
using Clinic.Core.Exceptions;

namespace Clinic.Core.Features.Care.Entities;

/// <summary>
/// پیوند یک فایل (MediaFile) به پروندهٔ بیمار. فایل فیزیکی در فیچر Files
/// می‌ماند؛ اینجا فقط وابستگی بالینی (نوع مدرک، ویزیت مرتبط، عنوان) ثبت می‌شود.
/// </summary>
public sealed class PatientAttachment : BaseEntity
{
    public const int TitleMaxLength = 150;

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid PatientId { get; private set; }
    public Guid MediaFileId { get; private set; }
    public Guid? EncounterId { get; private set; }
    public string Kind { get; private set; } = AttachmentKinds.Other;
    public string? Title { get; private set; }

    private PatientAttachment() { } // EF

    public static PatientAttachment Create(Guid patientId, Guid mediaFileId, string? kind,
        Guid? encounterId, string? title, DateTime nowUtc)
    {
        if (patientId == Guid.Empty || mediaFileId == Guid.Empty)
            throw new AppValidationException("بیمار یا فایل نامعتبر است.");

        var normalizedKind = (kind ?? string.Empty).Trim().ToLowerInvariant();
        if (normalizedKind.Length == 0) normalizedKind = AttachmentKinds.Other;
        if (normalizedKind is not (AttachmentKinds.Lab or AttachmentKinds.Imaging
                or AttachmentKinds.Prescription or AttachmentKinds.Consent or AttachmentKinds.Other))
            throw new AppValidationException("نوع پیوست نامعتبر است.");

        var name = (title ?? string.Empty).Trim();
        return new PatientAttachment
        {
            PatientId = patientId,
            MediaFileId = mediaFileId,
            EncounterId = encounterId,
            Kind = normalizedKind,
            Title = name.Length == 0 ? null : name[..Math.Min(name.Length, TitleMaxLength)],
            CreatedAt = nowUtc,
        };
    }
}

public static class AttachmentKinds
{
    public const string Lab = "lab";
    public const string Imaging = "imaging";
    public const string Prescription = "prescription";
    public const string Consent = "consent";
    public const string Other = "other";
}
