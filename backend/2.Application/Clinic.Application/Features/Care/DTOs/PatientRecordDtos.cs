namespace Clinic.Application.Features.Care.DTOs;

/// <summary>درخواست افزودن حساسیت/آلرژی.</summary>
public sealed class PatientAllergyRequest
{
    public string? Substance { get; set; }
    public string? Severity { get; set; }
    public string? Note { get; set; }
}

/// <summary>درخواست افزودن بیماری مزمن/زمینه.</summary>
public sealed class PatientConditionRequest
{
    public string? Name { get; set; }
    public DateTime? SinceDate { get; set; }
    public string? Note { get; set; }
}

/// <summary>درخواست افزودن سابقهٔ خانوادگی.</summary>
public sealed class PatientFamilyHistoryRequest
{
    public string? Relation { get; set; }
    public string? Condition { get; set; }
}

/// <summary>درخواست پیوند یک فایل آپلودشده به پروندهٔ بیمار.</summary>
public sealed class PatientAttachmentRequest
{
    public Guid MediaFileId { get; set; }
    public string? Kind { get; set; }
    public Guid? EncounterId { get; set; }
    public string? Title { get; set; }
}

/// <summary>درخواست تنظیم گروه خونی.</summary>
public sealed class SetBloodTypeRequest
{
    public string? BloodType { get; set; }
}

public sealed class PatientAllergyDto
{
    public Guid Id { get; set; }
    public string Substance { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty;
    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class PatientConditionDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTime? SinceDate { get; set; }
    public bool IsActive { get; set; }
    public string? Note { get; set; }
}

public sealed class PatientFamilyHistoryDto
{
    public Guid Id { get; set; }
    public string Relation { get; set; } = string.Empty;
    public string Condition { get; set; } = string.Empty;
}

public sealed class PatientAttachmentDto
{
    public Guid Id { get; set; }
    public Guid MediaFileId { get; set; }
    public Guid? EncounterId { get; set; }
    public string Kind { get; set; } = string.Empty;
    public string? Title { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>خلاصهٔ بالینی بیمار که پزشک هنگام ویزیت/نسخه می‌بیند (هشدارها).</summary>
public sealed class PatientSummaryDto
{
    public PatientDto Patient { get; set; } = new();
    public IReadOnlyList<PatientAllergyDto> Allergies { get; set; } = Array.Empty<PatientAllergyDto>();
    public IReadOnlyList<PatientConditionDto> Conditions { get; set; } = Array.Empty<PatientConditionDto>();
    public IReadOnlyList<PatientFamilyHistoryDto> FamilyHistories { get; set; } = Array.Empty<PatientFamilyHistoryDto>();
    public IReadOnlyList<PatientAttachmentDto> Attachments { get; set; } = Array.Empty<PatientAttachmentDto>();
}
