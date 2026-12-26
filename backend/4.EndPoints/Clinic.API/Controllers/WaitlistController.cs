using Clinic.Application.Common.Helpers;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Application.Features.Care.UseCases;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinic.API.Controllers;

/// <summary>
/// لیست انتظار (waitlist). مجوز در UseCase بررسی می‌شود.
/// </summary>
[ApiController]
[Authorize]
[Produces("application/json")]
public sealed class WaitlistController : ControllerBase
{
    private readonly AddWaitlistUseCase _add;
    private readonly ListWaitlistUseCase _list;
    private readonly SetWaitlistStatusUseCase _setStatus;
    private readonly RemoveWaitlistUseCase _remove;

    public WaitlistController(AddWaitlistUseCase add, ListWaitlistUseCase list,
        SetWaitlistStatusUseCase setStatus, RemoveWaitlistUseCase remove)
    {
        _add = add;
        _list = list;
        _setStatus = setStatus;
        _remove = remove;
    }

    [HttpGet("api/care/waitlist")]
    public async Task<IActionResult> List([FromQuery] Guid? doctorId, [FromQuery] bool? onlyActive,
        CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Success(await _list.ExecuteAsync(doctorId, onlyActive ?? true, cancellationToken)));

    [HttpPost("api/care/waitlist")]
    public async Task<IActionResult> Add([FromBody] AddWaitlistRequest request, CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Created(await _add.ExecuteAsync(request, cancellationToken)));

    [HttpPut("api/care/waitlist/{id:guid}/status")]
    public async Task<IActionResult> SetStatus(Guid id, [FromBody] SetStatusRequest request,
        CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Success(await _setStatus.ExecuteAsync(id, request.Status, cancellationToken)));

    [HttpDelete("api/care/waitlist/{id:guid}")]
    public async Task<IActionResult> Remove(Guid id, CancellationToken cancellationToken)
    {
        await _remove.ExecuteAsync(id, cancellationToken);
        return Ok(ApiResponseHelper.Success());
    }

    public sealed record SetStatusRequest(string Status);
}
