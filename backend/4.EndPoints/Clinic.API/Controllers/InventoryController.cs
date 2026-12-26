using Clinic.Application.Common.Helpers;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Application.Features.Care.UseCases;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinic.API.Controllers;

/// <summary>
/// موجودی انبار (دارو/مواد/تجهیزات). مجوز در UseCase بررسی می‌شود.
/// </summary>
[ApiController]
[Authorize]
[Produces("application/json")]
public sealed class InventoryController : ControllerBase
{
    private readonly CreateInventoryItemUseCase _create;
    private readonly ListInventoryUseCase _list;
    private readonly UpdateInventoryItemUseCase _update;
    private readonly AdjustStockUseCase _adjust;

    public InventoryController(CreateInventoryItemUseCase create, ListInventoryUseCase list,
        UpdateInventoryItemUseCase update, AdjustStockUseCase adjust)
    {
        _create = create;
        _list = list;
        _update = update;
        _adjust = adjust;
    }

    [HttpGet("api/care/inventory")]
    public async Task<IActionResult> List([FromQuery] string? category, [FromQuery] bool? onlyActive,
        [FromQuery] bool? onlyLow, CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Success(await _list.ExecuteAsync(category, onlyActive ?? true, onlyLow ?? false, cancellationToken)));

    [HttpPost("api/care/inventory")]
    public async Task<IActionResult> Create([FromBody] InventoryItemRequest request, CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Created(await _create.ExecuteAsync(request, cancellationToken)));

    [HttpPut("api/care/inventory/{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] InventoryItemRequest request, CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Success(await _update.ExecuteAsync(id, request, cancellationToken)));

    [HttpPut("api/care/inventory/{id:guid}/stock")]
    public async Task<IActionResult> Adjust(Guid id, [FromBody] AdjustStockRequest request, CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Success(await _adjust.ExecuteAsync(id, request, cancellationToken)));
}
