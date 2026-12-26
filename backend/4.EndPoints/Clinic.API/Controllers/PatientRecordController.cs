using Clinic.Application.Common.Helpers;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Application.Features.Care.UseCases;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinic.API.Controllers;

/// <summary>
/// پروندهٔ ساخت‌یافتهٔ بیمار: آلرژی، بیماری مزمن، سابقهٔ خانوادگی، پیوست و گروه خونی.
///
/// <para>
/// ⚠️ مجوز داخل UseCase بررسی می‌شود (<c>care.read</c> / <c>care.write</c>)؛
/// این‌جا فقط احراز هویت است. کنترلر جدا نگه داشته شد تا <c>CareController</c>
/// از سقف خط معماری عبور نکند.
/// </para>
/// </summary>
[ApiController]
[Route("api/care/patients")]
[Authorize]
[Produces("application/json")]
public sealed class PatientRecordController : ControllerBase
{
    private readonly GetPatientSummaryUseCase _summary;
    private readonly AddPatientAllergyUseCase _addAllergy;
    private readonly RemovePatientAllergyUseCase _removeAllergy;
    private readonly AddPatientConditionUseCase _addCondition;
    private readonly RemovePatientConditionUseCase _removeCondition;
    private readonly AddPatientFamilyHistoryUseCase _addFamily;
    private readonly RemovePatientFamilyHistoryUseCase _removeFamily;
    private readonly AddPatientAttachmentUseCase _addAttachment;
    private readonly RemovePatientAttachmentUseCase _removeAttachment;
    private readonly SetPatientBloodTypeUseCase _setBloodType;
    private readonly SetPatientEmergencyContactUseCase _setEmergency;
    private readonly GetPatientMedicationsUseCase _medications;

    public PatientRecordController(GetPatientSummaryUseCase summary,
        AddPatientAllergyUseCase addAllergy, RemovePatientAllergyUseCase removeAllergy,
        AddPatientConditionUseCase addCondition, RemovePatientConditionUseCase removeCondition,
        AddPatientFamilyHistoryUseCase addFamily, RemovePatientFamilyHistoryUseCase removeFamily,
        AddPatientAttachmentUseCase addAttachment, RemovePatientAttachmentUseCase removeAttachment,
        SetPatientBloodTypeUseCase setBloodType, SetPatientEmergencyContactUseCase setEmergency,
        GetPatientMedicationsUseCase medications)
    {
        _summary = summary;
        _addAllergy = addAllergy;
        _removeAllergy = removeAllergy;
        _addCondition = addCondition;
        _removeCondition = removeCondition;
        _addFamily = addFamily;
        _removeFamily = removeFamily;
        _addAttachment = addAttachment;
        _removeAttachment = removeAttachment;
        _setBloodType = setBloodType;
        _setEmergency = setEmergency;
        _medications = medications;
    }

    [HttpGet("{id:guid}/summary")]
    public async Task<IActionResult> Summary(Guid id, CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Success(await _summary.ExecuteAsync(id, cancellationToken)));

    [HttpPut("{id:guid}/blood-type")]
    public async Task<IActionResult> BloodType(Guid id, [FromBody] SetBloodTypeRequest request,
        CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Success(await _setBloodType.ExecuteAsync(id, request, cancellationToken)));

    [HttpPut("{id:guid}/emergency-contact")]
    public async Task<IActionResult> EmergencyContact(Guid id, [FromBody] SetEmergencyContactRequest request,
        CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Success(await _setEmergency.ExecuteAsync(id, request, cancellationToken)));

    [HttpGet("{id:guid}/medications")]
    public async Task<IActionResult> Medications(Guid id, [FromQuery] int take = 100, CancellationToken cancellationToken = default)
        => Ok(ApiResponseHelper.Success(await _medications.ExecuteAsync(id, take, cancellationToken)));

    // ---------- آلرژی ----------
    [HttpPost("{id:guid}/allergies")]
    public async Task<IActionResult> AddAllergy(Guid id, [FromBody] PatientAllergyRequest request,
        CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Created(await _addAllergy.ExecuteAsync(id, request, cancellationToken)));

    [HttpDelete("allergies/{allergyId:guid}")]
    public async Task<IActionResult> RemoveAllergy(Guid allergyId, CancellationToken cancellationToken)
    {
        await _removeAllergy.ExecuteAsync(allergyId, cancellationToken);
        return Ok(ApiResponseHelper.Success());
    }

    // ---------- بیماری مزمن ----------
    [HttpPost("{id:guid}/conditions")]
    public async Task<IActionResult> AddCondition(Guid id, [FromBody] PatientConditionRequest request,
        CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Created(await _addCondition.ExecuteAsync(id, request, cancellationToken)));

    [HttpDelete("conditions/{conditionId:guid}")]
    public async Task<IActionResult> RemoveCondition(Guid conditionId, CancellationToken cancellationToken)
    {
        await _removeCondition.ExecuteAsync(conditionId, cancellationToken);
        return Ok(ApiResponseHelper.Success());
    }

    // ---------- سابقهٔ خانوادگی ----------
    [HttpPost("{id:guid}/family-history")]
    public async Task<IActionResult> AddFamily(Guid id, [FromBody] PatientFamilyHistoryRequest request,
        CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Created(await _addFamily.ExecuteAsync(id, request, cancellationToken)));

    [HttpDelete("family-history/{historyId:guid}")]
    public async Task<IActionResult> RemoveFamily(Guid historyId, CancellationToken cancellationToken)
    {
        await _removeFamily.ExecuteAsync(historyId, cancellationToken);
        return Ok(ApiResponseHelper.Success());
    }

    // ---------- پیوست ----------
    [HttpPost("{id:guid}/attachments")]
    public async Task<IActionResult> AddAttachment(Guid id, [FromBody] PatientAttachmentRequest request,
        CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Created(await _addAttachment.ExecuteAsync(id, request, cancellationToken)));

    [HttpDelete("attachments/{attachmentId:guid}")]
    public async Task<IActionResult> RemoveAttachment(Guid attachmentId, CancellationToken cancellationToken)
    {
        await _removeAttachment.ExecuteAsync(attachmentId, cancellationToken);
        return Ok(ApiResponseHelper.Success());
    }
}
