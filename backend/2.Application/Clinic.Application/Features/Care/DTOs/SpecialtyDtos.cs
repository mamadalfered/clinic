namespace Clinic.Application.Features.Care.DTOs;

public sealed class DentalEntryRequest
{
    public int ToothNumber { get; set; }
    public string? Finding { get; set; }
    public string? Surface { get; set; }
    public string? Note { get; set; }
}

public sealed class DentalEntryDto
{
    public Guid Id { get; set; }
    public int ToothNumber { get; set; }
    public string Finding { get; set; } = string.Empty;
    public string? Surface { get; set; }
    public string? Note { get; set; }
}

public sealed class PregnancyRequest
{
    public Guid DoctorId { get; set; }
    public DateTime? LmpDate { get; set; }
    public DateTime? Edd { get; set; }
    public string? Note { get; set; }
}

public sealed class PregnancyDto
{
    public Guid Id { get; set; }
    public Guid PatientId { get; set; }
    public Guid DoctorId { get; set; }
    public DateTime? LmpDate { get; set; }
    public DateTime Edd { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Note { get; set; }
    public IReadOnlyList<PrenatalVisitDto> Visits { get; set; } = Array.Empty<PrenatalVisitDto>();
}

public sealed class PrenatalVisitRequest
{
    public DateTime VisitDate { get; set; }
    public int GestationalWeek { get; set; }
    public decimal? FundalHeightCm { get; set; }
    public int? FetalHeartBpm { get; set; }
    public string? Note { get; set; }
}

public sealed class PrenatalVisitDto
{
    public Guid Id { get; set; }
    public DateTime VisitDate { get; set; }
    public int GestationalWeek { get; set; }
    public decimal? FundalHeightCm { get; set; }
    public int? FetalHeartBpm { get; set; }
    public string? Note { get; set; }
}

public sealed class SetPregnancyStatusRequest
{
    public string? Status { get; set; }
}

public sealed class UltrasoundRequest
{
    public Guid? EncounterId { get; set; }
    public string? Region { get; set; }
    public string? Findings { get; set; }
    public string? Impression { get; set; }
    public DateTime? ExaminedAt { get; set; }
}

public sealed class UltrasoundDto
{
    public Guid Id { get; set; }
    public Guid? EncounterId { get; set; }
    public string Region { get; set; } = string.Empty;
    public string Findings { get; set; } = string.Empty;
    public string? Impression { get; set; }
    public DateTime ExaminedAt { get; set; }
}
