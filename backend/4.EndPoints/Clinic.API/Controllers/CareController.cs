using Clinic.Application.Common.Helpers;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Application.Features.Care.UseCases;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinic.API.Controllers;

/// <summary>
/// پذیرش کلینیک — بیمار، پزشک، خدمت، برنامهٔ حضور و نوبت.
///
/// <para>
/// ⚠️ مسیرها: <c>GET/POST /api/care/...</c>. بررسی مجوز داخل UseCase انجام
/// می‌شود (<c>care.read</c> / <c>care.write</c>)؛ این‌جا فقط احراز هویت است.
/// </para>
/// </summary>
[ApiController]
[Route("api/care")]
[Authorize]
[Produces("application/json")]
public sealed class CareController : ControllerBase
{
    private readonly ListPatientsUseCase _listPatients;
    private readonly CreatePatientUseCase _createPatient;
    private readonly GetPatientHistoryUseCase _patientHistory;

    private readonly ListDoctorsUseCase _listDoctors;
    private readonly CreateDoctorUseCase _createDoctor;
    private readonly UpdateDoctorUseCase _updateDoctor;

    private readonly ListServicesUseCase _listServices;
    private readonly CreateServiceUseCase _createService;

    private readonly GetDoctorScheduleUseCase _getSchedule;
    private readonly SetDoctorScheduleUseCase _setSchedule;
    private readonly GetDoctorAvailabilityUseCase _availability;

    private readonly ListAppointmentsUseCase _listAppointments;
    private readonly BookAppointmentUseCase _bookAppointment;
    private readonly CancelAppointmentUseCase _cancelAppointment;
    private readonly RescheduleAppointmentUseCase _rescheduleAppointment;

    private readonly CreateEncounterUseCase _createEncounter;
    private readonly ListPatientEncountersUseCase _listEncounters;
    private readonly CreatePrescriptionUseCase _createPrescription;
    private readonly ListEncounterPrescriptionsUseCase _listPrescriptions;

    public CareController(
        ListPatientsUseCase listPatients, CreatePatientUseCase createPatient,
        GetPatientHistoryUseCase patientHistory,
        ListDoctorsUseCase listDoctors, CreateDoctorUseCase createDoctor,
        UpdateDoctorUseCase updateDoctor,
        ListServicesUseCase listServices, CreateServiceUseCase createService,
        GetDoctorScheduleUseCase getSchedule, SetDoctorScheduleUseCase setSchedule,
        GetDoctorAvailabilityUseCase availability,
        ListAppointmentsUseCase listAppointments, BookAppointmentUseCase bookAppointment,
        CancelAppointmentUseCase cancelAppointment,
        RescheduleAppointmentUseCase rescheduleAppointment,
        CreateEncounterUseCase createEncounter, ListPatientEncountersUseCase listEncounters,
        CreatePrescriptionUseCase createPrescription, ListEncounterPrescriptionsUseCase listPrescriptions)
    {
        _listPatients = listPatients;
        _createPatient = createPatient;
        _patientHistory = patientHistory;
        _listDoctors = listDoctors;
        _createDoctor = createDoctor;
        _updateDoctor = updateDoctor;
        _listServices = listServices;
        _createService = createService;
        _getSchedule = getSchedule;
        _setSchedule = setSchedule;
        _availability = availability;
        _listAppointments = listAppointments;
        _bookAppointment = bookAppointment;
        _cancelAppointment = cancelAppointment;
        _rescheduleAppointment = rescheduleAppointment;
        _createEncounter = createEncounter;
        _listEncounters = listEncounters;
        _createPrescription = createPrescription;
        _listPrescriptions = listPrescriptions;
    }

    // ---------- بیمار ----------

    [HttpGet("patients")]
    public async Task<IActionResult> Patients([FromQuery] string? search,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
        => Ok(ApiResponseHelper.Success(
            await _listPatients.ExecuteAsync(search, page, pageSize, cancellationToken)));

    [HttpPost("patients")]
    public async Task<IActionResult> CreatePatient([FromBody] PatientRequest request,
        CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Created(
            await _createPatient.ExecuteAsync(request, cancellationToken)));

    [HttpGet("patients/{id:guid}/history")]
    public async Task<IActionResult> PatientHistory(Guid id, CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Success(await _patientHistory.ExecuteAsync(id, cancellationToken)));

    // ---------- پزشک ----------

    [HttpGet("doctors")]
    public async Task<IActionResult> Doctors([FromQuery] string? specialty,
        [FromQuery] bool? onlyActive, CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Success(
            await _listDoctors.ExecuteAsync(specialty, onlyActive, cancellationToken)));

    [HttpPost("doctors")]
    public async Task<IActionResult> CreateDoctor([FromBody] DoctorRequest request,
        CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Created(await _createDoctor.ExecuteAsync(request, cancellationToken)));

    [HttpPut("doctors/{id:guid}")]
    public async Task<IActionResult> UpdateDoctor(Guid id, [FromBody] DoctorRequest request,
        [FromQuery] bool? isActive, CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Success(
            await _updateDoctor.ExecuteAsync(id, request, isActive, cancellationToken)));

    // ---------- برنامهٔ حضور ----------

    [HttpGet("doctors/{id:guid}/schedule")]
    public async Task<IActionResult> Schedule(Guid id, CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Success(await _getSchedule.ExecuteAsync(id, cancellationToken)));

    [HttpPut("doctors/{id:guid}/schedule")]
    public async Task<IActionResult> SetSchedule(Guid id, [FromBody] SetScheduleRequest request,
        CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Success(
            await _setSchedule.ExecuteAsync(id, request, cancellationToken)));

    /// <summary>اسلات آزاد یک پزشک در یک تاریخ محلی (YYYY-MM-DD).</summary>
    [HttpGet("doctors/{id:guid}/slots")]
    public async Task<IActionResult> Slots(Guid id, [FromQuery] string? date,
        CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Success(await _availability.ExecuteAsync(id, date, cancellationToken)));

    // ---------- خدمت ----------

    [HttpGet("services")]
    public async Task<IActionResult> Services([FromQuery] string? specialty,
        [FromQuery] bool? onlyActive, CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Success(
            await _listServices.ExecuteAsync(specialty, onlyActive, cancellationToken)));

    [HttpPost("services")]
    public async Task<IActionResult> CreateService([FromBody] ClinicServiceRequest request,
        CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Created(
            await _createService.ExecuteAsync(request, cancellationToken)));

    // ---------- نوبت ----------

    [HttpGet("appointments")]
    public async Task<IActionResult> Appointments([FromQuery] Guid? doctorId,
        [FromQuery] DateTime? fromUtc, [FromQuery] DateTime? toUtc,
        CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Success(
            await _listAppointments.ExecuteAsync(doctorId, fromUtc, toUtc, cancellationToken)));

    [HttpPost("appointments")]
    public async Task<IActionResult> Book([FromBody] BookAppointmentRequest request,
        CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Created(
            await _bookAppointment.ExecuteAsync(request, cancellationToken)));

    [HttpPost("appointments/{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id, [FromBody] CancelRequest? request,
        CancellationToken cancellationToken)
    {
        await _cancelAppointment.ExecuteAsync(id, request?.Reason, cancellationToken);
        return Ok(ApiResponseHelper.Success());
    }

    [HttpPut("appointments/{id:guid}/reschedule")]
    public async Task<IActionResult> Reschedule(Guid id, [FromBody] RescheduleRequest request,
        CancellationToken cancellationToken)
    {
        await _rescheduleAppointment.ExecuteAsync(id, request, cancellationToken);
        return Ok(ApiResponseHelper.Success());
    }

    /// <summary>بدنهٔ لغو — دلیل اختیاری است.</summary>
    public sealed class CancelRequest
    {
        public string? Reason { get; set; }
    }

    // ---------- ویزیت و نسخه ----------

    [HttpGet("patients/{id:guid}/encounters")]
    public async Task<IActionResult> Encounters(Guid id, CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Success(await _listEncounters.ExecuteAsync(id, cancellationToken)));

    [HttpPost("patients/{id:guid}/encounters")]
    public async Task<IActionResult> CreateEncounter(Guid id, [FromBody] EncounterRequest request,
        CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Created(await _createEncounter.ExecuteAsync(id, request, cancellationToken)));

    [HttpGet("encounters/{id:guid}/prescriptions")]
    public async Task<IActionResult> Prescriptions(Guid id, CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Success(await _listPrescriptions.ExecuteAsync(id, cancellationToken)));

    [HttpPost("encounters/{id:guid}/prescriptions")]
    public async Task<IActionResult> CreatePrescription(Guid id, [FromBody] PrescriptionRequest request,
        CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Created(await _createPrescription.ExecuteAsync(id, request, cancellationToken)));
}
