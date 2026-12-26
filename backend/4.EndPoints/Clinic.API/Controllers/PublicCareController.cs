using Clinic.Application.Common.Helpers;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Application.Features.Care.UseCases;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Clinic.API.Controllers;

/// <summary>
/// مسیرهای عمومی بیمار (بدون نیاز به ورود): فهرست پزشک/خدمت، اسلات آزاد و
/// رزرو آنلاین. رزرو با <c>write-strict</c> محدود نرخ می‌شود.
///
/// <para>
/// ⚠️ قیمت/بیعانه در UseCase از دیتابیس خوانده می‌شود؛ مقدار ارسالی مرورگر
/// هرگز ملاک نیست. رزرو با بیعانه، hold با مهلت دارد (سرویس زمان‌بندی‌شده
/// منقضی‌ها را آزاد می‌کند).
/// </para>
/// </summary>
[ApiController]
[Route("api/public")]
[AllowAnonymous]
[Produces("application/json")]
public sealed class PublicCareController : ControllerBase
{
    private readonly ListPublicDoctorsUseCase _doctors;
    private readonly ListPublicServicesUseCase _services;
    private readonly ListPublicSpecialtiesUseCase _specialties;
    private readonly GetPublicAvailabilityUseCase _availability;
    private readonly BookOnlineAppointmentUseCase _bookOnline;
    private readonly GetQueueBoardUseCase _board;

    public PublicCareController(ListPublicDoctorsUseCase doctors, ListPublicServicesUseCase services,
        ListPublicSpecialtiesUseCase specialties, GetPublicAvailabilityUseCase availability,
        BookOnlineAppointmentUseCase bookOnline, GetQueueBoardUseCase board)
    {
        _doctors = doctors;
        _services = services;
        _specialties = specialties;
        _availability = availability;
        _bookOnline = bookOnline;
        _board = board;
    }

    [HttpGet("specialties")]
    public async Task<IActionResult> Specialties(CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Success(await _specialties.ExecuteAsync(cancellationToken)));

    [HttpGet("doctors")]
    public async Task<IActionResult> Doctors([FromQuery] string? specialty,
        CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Success(await _doctors.ExecuteAsync(specialty, cancellationToken)));

    [HttpGet("services")]
    public async Task<IActionResult> Services([FromQuery] string? specialty,
        CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Success(await _services.ExecuteAsync(specialty, cancellationToken)));

    [HttpGet("doctors/{id:guid}/availability")]
    public async Task<IActionResult> Availability(Guid id, [FromQuery] string? date,
        CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Success(await _availability.ExecuteAsync(id, date, cancellationToken)));

    [HttpPost("appointments")]
    [EnableRateLimiting("write-strict")]
    public async Task<IActionResult> Book([FromBody] OnlineBookingRequest request,
        CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Created(await _bookOnline.ExecuteAsync(request, cancellationToken)));

    /// <summary>برد نمایشگر سالن (عمومی، بدون دادهٔ شخصی).</summary>
    [HttpGet("queue/{doctorId:guid}")]
    public async Task<IActionResult> Board(Guid doctorId, CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Success(await _board.ExecuteAsync(doctorId, cancellationToken)));
}
