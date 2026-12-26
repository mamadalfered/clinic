namespace Clinic.Application.Features.Care.DTOs;

/// <summary>پروندهٔ بیمار: مشخصات و تاریخچهٔ نوبت‌ها.</summary>
public sealed class PatientHistoryDto
{
    public PatientDto Patient { get; set; } = new();
    public IReadOnlyList<AppointmentDto> Appointments { get; set; } = Array.Empty<AppointmentDto>();
}
