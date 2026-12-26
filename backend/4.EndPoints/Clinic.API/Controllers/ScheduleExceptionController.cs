using Clinic.Application.Common.Helpers;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Application.Features.Care.UseCases;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinic.API.Controllers;

/// <summary>
/// استثنای برنامهٔ حضور (مرخصی/تعطیلی/شیفت اضافه). مجوز در UseCase بررسی می‌شود.
/// </summary>
[ApiController]
[Authorize]
[Produces("application/json")]
public sealed class ScheduleExceptionController : ControllerBase
{
    private readonly AddScheduleExceptionUseCase _add;
    private readonly ListScheduleExceptionsUseCase _list;
    private readonly RemoveScheduleExceptionUseCase _remove;

    public ScheduleExceptionController(AddScheduleExceptionUseCase add, ListScheduleExceptionsUseCase list,
        RemoveScheduleExceptionUseCase remove)
    {
        _add = add;
        _list = list;
        _remove = remove;
    }

    [HttpGet("api/care/doctors/{doctorId:guid}/exceptions")]
    public async Task<IActionResult> List(Guid doctorId, [FromQuery] string? from, [FromQuery] string? to,
        CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Success(await _list.ExecuteAsync(doctorId, from, to, cancellationToken)));

    [HttpPost("api/care/doctors/{doctorId:guid}/exceptions")]
    public async Task<IActionResult> Add(Guid doctorId, [FromBody] ScheduleExceptionRequest request,
        CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Created(await _add.ExecuteAsync(doctorId, request, cancellationToken)));

    [HttpDelete("api/care/exceptions/{id:guid}")]
    public async Task<IActionResult> Remove(Guid id, CancellationToken cancellationToken)
    {
        await _remove.ExecuteAsync(id, cancellationToken);
        return Ok(ApiResponseHelper.Success());
    }
}
