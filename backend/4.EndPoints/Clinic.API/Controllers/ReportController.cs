using Clinic.Application.Common.Helpers;
using Clinic.Application.Features.Care.UseCases;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinic.API.Controllers;

/// <summary>
/// گزارش و داشبورد مدیریتی (فقط‌خواندنی).
///
/// <para>
/// ⚠️ مجوز <c>care.read</c> داخل UseCase بررسی می‌شود. بازهٔ زمانی اختیاری است؛
/// پیش‌فرض ۳۰ روز گذشته.
/// </para>
/// </summary>
[ApiController]
[Route("api/reports")]
[Authorize]
[Produces("application/json")]
public sealed class ReportController : ControllerBase
{
    private readonly GetDashboardUseCase _dashboard;
    private readonly GetRevenueTrendUseCase _revenue;
    private readonly GetAppointmentsTrendUseCase _appointments;
    private readonly GetDoctorPerformanceUseCase _doctors;

    public ReportController(GetDashboardUseCase dashboard, GetRevenueTrendUseCase revenue,
        GetAppointmentsTrendUseCase appointments, GetDoctorPerformanceUseCase doctors)
    {
        _dashboard = dashboard;
        _revenue = revenue;
        _appointments = appointments;
        _doctors = doctors;
    }

    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard([FromQuery] DateTime? fromUtc, [FromQuery] DateTime? toUtc,
        CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Success(await _dashboard.ExecuteAsync(fromUtc, toUtc, cancellationToken)));

    [HttpGet("revenue")]
    public async Task<IActionResult> Revenue([FromQuery] DateTime? fromUtc, [FromQuery] DateTime? toUtc,
        CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Success(await _revenue.ExecuteAsync(fromUtc, toUtc, cancellationToken)));

    [HttpGet("appointments")]
    public async Task<IActionResult> Appointments([FromQuery] DateTime? fromUtc, [FromQuery] DateTime? toUtc,
        CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Success(await _appointments.ExecuteAsync(fromUtc, toUtc, cancellationToken)));

    [HttpGet("doctors")]
    public async Task<IActionResult> Doctors([FromQuery] DateTime? fromUtc, [FromQuery] DateTime? toUtc,
        CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Success(await _doctors.ExecuteAsync(fromUtc, toUtc, cancellationToken)));
}
