using Clinic.Application.Common.Helpers;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Application.Features.Care.UseCases;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinic.API.Controllers;

/// <summary>
/// مدیریت کاتالوگ تخصص‌ها. مجوز داخل UseCase بررسی می‌شود
/// (<c>care.read</c> / <c>care.write</c>).
/// </summary>
[ApiController]
[Authorize]
[Produces("application/json")]
public sealed class ClinicSpecialtiesController : ControllerBase
{
    private readonly ListSpecialtiesUseCase _list;
    private readonly CreateSpecialtyUseCase _create;
    private readonly UpdateSpecialtyUseCase _update;
    private readonly DeleteSpecialtyUseCase _delete;

    public ClinicSpecialtiesController(ListSpecialtiesUseCase list, CreateSpecialtyUseCase create,
        UpdateSpecialtyUseCase update, DeleteSpecialtyUseCase delete)
    {
        _list = list;
        _create = create;
        _update = update;
        _delete = delete;
    }

    [HttpGet("api/care/specialties")]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Success(await _list.ExecuteAsync(cancellationToken)));

    [HttpPost("api/care/specialties")]
    public async Task<IActionResult> Create([FromBody] SpecialtyCreateRequest request,
        CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Created(await _create.ExecuteAsync(request, cancellationToken)));

    [HttpPut("api/care/specialties/{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] SpecialtyUpdateRequest request,
        CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Success(await _update.ExecuteAsync(id, request, cancellationToken)));

    [HttpDelete("api/care/specialties/{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _delete.ExecuteAsync(id, cancellationToken);
        return Ok(ApiResponseHelper.Success());
    }
}
