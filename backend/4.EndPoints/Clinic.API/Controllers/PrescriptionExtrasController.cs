using Clinic.Application.Common.Helpers;
using Clinic.Application.Features.Care.UseCases;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinic.API.Controllers;

/// <summary>
/// عملیات تکمیلی نسخه: تکرار (refill) و بررسی تداخل دارویی. مجوز در UseCase.
/// </summary>
[ApiController]
[Authorize]
[Produces("application/json")]
public sealed class PrescriptionExtrasController : ControllerBase
{
    private readonly IssueRefillUseCase _refill;
    private readonly CheckInteractionsUseCase _check;
    private readonly CreateInteractionRuleUseCase _createRule;
    private readonly ListInteractionRulesUseCase _listRules;

    public PrescriptionExtrasController(IssueRefillUseCase refill, CheckInteractionsUseCase check,
        CreateInteractionRuleUseCase createRule, ListInteractionRulesUseCase listRules)
    {
        _refill = refill;
        _check = check;
        _createRule = createRule;
        _listRules = listRules;
    }

    [HttpPut("api/care/prescriptions/{prescriptionId:guid}/items/{itemId:guid}/refill")]
    public async Task<IActionResult> Refill(Guid prescriptionId, Guid itemId, CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Success(await _refill.ExecuteAsync(prescriptionId, itemId, cancellationToken)));

    [HttpPost("api/care/drug-interactions/check")]
    public async Task<IActionResult> Check([FromBody] CheckInteractionsRequest request, CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Success(await _check.ExecuteAsync(request.DrugNames ?? new List<string>(), cancellationToken)));

    [HttpGet("api/care/drug-interactions")]
    public async Task<IActionResult> ListRules(CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Success(await _listRules.ExecuteAsync(cancellationToken)));

    [HttpPost("api/care/drug-interactions")]
    public async Task<IActionResult> CreateRule([FromBody] Clinic.Application.Features.Care.DTOs.InteractionRuleRequest request,
        CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Created(await _createRule.ExecuteAsync(request, cancellationToken)));

    public sealed record CheckInteractionsRequest(List<string> DrugNames);
}
