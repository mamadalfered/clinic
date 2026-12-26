namespace Clinic.Application.Features.Care.DTOs;

public sealed class StatusCountDto
{
    public string Status { get; set; } = string.Empty;
    public int Count { get; set; }
}

public sealed class RevenuePointDto
{
    public DateTime Day { get; set; }
    public decimal Amount { get; set; }
}

public sealed class AppointmentPointDto
{
    public DateTime Day { get; set; }
    public int Total { get; set; }
    public int Completed { get; set; }
    public int Cancelled { get; set; }
}

public sealed class DoctorPerformanceDto
{
    public Guid DoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public int Appointments { get; set; }
    public int Completed { get; set; }
    public int NoShow { get; set; }
    public decimal Revenue { get; set; }
}

/// <summary>خلاصهٔ عملکرد و مالی کلینیک در یک بازه.</summary>
public sealed class DashboardDto
{
    public DateTime FromUtc { get; set; }
    public DateTime ToUtc { get; set; }
    public int TotalAppointments { get; set; }
    public int Completed { get; set; }
    public int NoShow { get; set; }
    public int Cancelled { get; set; }
    public IReadOnlyList<StatusCountDto> ByStatus { get; set; } = Array.Empty<StatusCountDto>();
    public decimal Revenue { get; set; }
    public decimal Expenses { get; set; }
    public decimal Net { get; set; }
    public int Patients { get; set; }
}
