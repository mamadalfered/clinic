using Clinic.Application.Common.Helpers;
using Clinic.Application.Features.Care.UseCases;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinic.API.Controllers;

/// <summary>
/// مسیرهای «خودِ کاربر» — بیمار واردشده نوبت‌های خودش را می‌بیند.
/// مالکیت بر اساس موبایلِ claim کاربر و لینک `Patient↔User` در UseCase.
/// </summary>
[ApiController]
[Route("api/me")]
[Authorize]
[Produces("application/json")]
public sealed class MeController : ControllerBase
{
    private readonly GetMyAppointmentsUseCase _myAppointments;
    private readonly GetMyDoctorUseCase _myDoctor;
    private readonly LinkMyDoctorUseCase _linkDoctor;

    public MeController(GetMyAppointmentsUseCase myAppointments, GetMyDoctorUseCase myDoctor,
        LinkMyDoctorUseCase linkDoctor)
    {
        _myAppointments = myAppointments;
        _myDoctor = myDoctor;
        _linkDoctor = linkDoctor;
    }

    [HttpGet("appointments")]
    public async Task<IActionResult> Appointments(CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Success(await _myAppointments.ExecuteAsync(cancellationToken)));

    [HttpGet("doctor")]
    public async Task<IActionResult> Doctor(CancellationToken cancellationToken)
    {
        var doctor = await _myDoctor.ExecuteAsync(cancellationToken);
        return doctor is null
            ? NotFound(ApiResponseHelper.Error("پزشکی به این حساب متصل نیست."))
            : Ok(ApiResponseHelper.Success(doctor));
    }

    [HttpPost("doctor/link")]
    public async Task<IActionResult> LinkDoctor(CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Success(await _linkDoctor.ExecuteAsync(cancellationToken)));
}
