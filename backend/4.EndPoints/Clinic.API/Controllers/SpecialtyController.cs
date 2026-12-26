using Clinic.Application.Common.Helpers;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Application.Features.Care.UseCases;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinic.API.Controllers;

/// <summary>
/// ماژول‌های تخصصی: دندون‌نگاری (روی ویزیت)، بارداری/مراقبت و سونوگرافی (روی بیمار).
///
/// <para>⚠️ مجوز داخل UseCase بررسی می‌شود (<c>care.read</c> / <c>care.write</c>).</para>
/// </summary>
[ApiController]
[Authorize]
[Produces("application/json")]
public sealed class SpecialtyController : ControllerBase
{
    private readonly AddDentalEntryUseCase _addDental;
    private readonly ListDentalEntriesUseCase _listDental;
    private readonly RemoveDentalEntryUseCase _removeDental;
    private readonly CreatePregnancyUseCase _createPregnancy;
    private readonly ListPregnanciesUseCase _listPregnancies;
    private readonly AddPrenatalVisitUseCase _addPrenatal;
    private readonly SetPregnancyStatusUseCase _setPregnancyStatus;
    private readonly AddUltrasoundUseCase _addUltrasound;
    private readonly ListUltrasoundUseCase _listUltrasound;
    private readonly RemoveUltrasoundUseCase _removeUltrasound;

    public SpecialtyController(AddDentalEntryUseCase addDental, ListDentalEntriesUseCase listDental,
        RemoveDentalEntryUseCase removeDental, CreatePregnancyUseCase createPregnancy,
        ListPregnanciesUseCase listPregnancies, AddPrenatalVisitUseCase addPrenatal,
        SetPregnancyStatusUseCase setPregnancyStatus, AddUltrasoundUseCase addUltrasound,
        ListUltrasoundUseCase listUltrasound, RemoveUltrasoundUseCase removeUltrasound)
    {
        _addDental = addDental;
        _listDental = listDental;
        _removeDental = removeDental;
        _createPregnancy = createPregnancy;
        _listPregnancies = listPregnancies;
        _addPrenatal = addPrenatal;
        _setPregnancyStatus = setPregnancyStatus;
        _addUltrasound = addUltrasound;
        _listUltrasound = listUltrasound;
        _removeUltrasound = removeUltrasound;
    }

    // ---------- دندون‌نگاری ----------
    [HttpGet("api/care/encounters/{encounterId:guid}/dental")]
    public async Task<IActionResult> Dental(Guid encounterId, CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Success(await _listDental.ExecuteAsync(encounterId, cancellationToken)));

    [HttpPost("api/care/encounters/{encounterId:guid}/dental")]
    public async Task<IActionResult> AddDental(Guid encounterId, [FromBody] DentalEntryRequest request,
        CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Created(await _addDental.ExecuteAsync(encounterId, request, cancellationToken)));

    [HttpDelete("api/care/dental/{id:guid}")]
    public async Task<IActionResult> RemoveDental(Guid id, CancellationToken cancellationToken)
    {
        await _removeDental.ExecuteAsync(id, cancellationToken);
        return Ok(ApiResponseHelper.Success());
    }

    // ---------- بارداری ----------
    [HttpGet("api/care/patients/{patientId:guid}/pregnancies")]
    public async Task<IActionResult> Pregnancies(Guid patientId, CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Success(await _listPregnancies.ExecuteAsync(patientId, cancellationToken)));

    [HttpPost("api/care/patients/{patientId:guid}/pregnancies")]
    public async Task<IActionResult> CreatePregnancy(Guid patientId, [FromBody] PregnancyRequest request,
        CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Created(await _createPregnancy.ExecuteAsync(patientId, request, cancellationToken)));

    [HttpPost("api/care/pregnancies/{pregnancyId:guid}/visits")]
    public async Task<IActionResult> AddPrenatal(Guid pregnancyId, [FromBody] PrenatalVisitRequest request,
        CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Created(await _addPrenatal.ExecuteAsync(pregnancyId, request, cancellationToken)));

    [HttpPut("api/care/pregnancies/{pregnancyId:guid}/status")]
    public async Task<IActionResult> PregnancyStatus(Guid pregnancyId, [FromBody] SetPregnancyStatusRequest request,
        CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Success(await _setPregnancyStatus.ExecuteAsync(pregnancyId, request, cancellationToken)));

    // ---------- سونوگرافی ----------
    [HttpGet("api/care/patients/{patientId:guid}/ultrasound")]
    public async Task<IActionResult> Ultrasound(Guid patientId, CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Success(await _listUltrasound.ExecuteAsync(patientId, cancellationToken)));

    [HttpPost("api/care/patients/{patientId:guid}/ultrasound")]
    public async Task<IActionResult> AddUltrasound(Guid patientId, [FromBody] UltrasoundRequest request,
        CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Created(await _addUltrasound.ExecuteAsync(patientId, request, cancellationToken)));

    [HttpDelete("api/care/ultrasound/{id:guid}")]
    public async Task<IActionResult> RemoveUltrasound(Guid id, CancellationToken cancellationToken)
    {
        await _removeUltrasound.ExecuteAsync(id, cancellationToken);
        return Ok(ApiResponseHelper.Success());
    }
}
