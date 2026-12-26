using Clinic.Application.Common.Helpers;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Application.Features.Care.UseCases;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinic.API.Controllers;

/// <summary>
/// مالی/صندوق — فاکتور، پرداخت، هزینه. مجوز `care.read`/`care.write` در UseCase.
/// </summary>
[ApiController]
[Route("api/billing")]
[Authorize]
[Produces("application/json")]
public sealed class BillingController : ControllerBase
{
    private readonly CreateInvoiceUseCase _createInvoice;
    private readonly ListPatientInvoicesUseCase _listInvoices;
    private readonly RecordPaymentUseCase _recordPayment;
    private readonly AddExpenseUseCase _addExpense;
    private readonly ListExpensesUseCase _listExpenses;
    private readonly ListSmsLogsUseCase _listSmsLogs;

    public BillingController(CreateInvoiceUseCase createInvoice, ListPatientInvoicesUseCase listInvoices,
        RecordPaymentUseCase recordPayment, AddExpenseUseCase addExpense, ListExpensesUseCase listExpenses,
        ListSmsLogsUseCase listSmsLogs)
    {
        _createInvoice = createInvoice;
        _listInvoices = listInvoices;
        _recordPayment = recordPayment;
        _addExpense = addExpense;
        _listExpenses = listExpenses;
        _listSmsLogs = listSmsLogs;
    }

    [HttpGet("patients/{patientId:guid}/invoices")]
    public async Task<IActionResult> Invoices(Guid patientId, CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Success(await _listInvoices.ExecuteAsync(patientId, cancellationToken)));

    [HttpPost("patients/{patientId:guid}/invoices")]
    public async Task<IActionResult> CreateInvoice(Guid patientId, [FromBody] CreateInvoiceRequest request,
        CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Created(await _createInvoice.ExecuteAsync(patientId, request, cancellationToken)));

    [HttpPost("patients/{patientId:guid}/payments")]
    public async Task<IActionResult> RecordPayment(Guid patientId, [FromBody] RecordPaymentRequest request,
        CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Created(await _recordPayment.ExecuteAsync(patientId, request, cancellationToken)));

    [HttpGet("expenses")]
    public async Task<IActionResult> Expenses([FromQuery] DateTime? fromUtc, [FromQuery] DateTime? toUtc,
        CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Success(await _listExpenses.ExecuteAsync(fromUtc, toUtc, cancellationToken)));

    [HttpPost("expenses")]
    public async Task<IActionResult> AddExpense([FromBody] AddExpenseRequest request,
        CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Created(await _addExpense.ExecuteAsync(request, cancellationToken)));

    [HttpGet("sms-logs")]
    public async Task<IActionResult> SmsLogs([FromQuery] int take = 100, CancellationToken cancellationToken = default)
        => Ok(ApiResponseHelper.Success(await _listSmsLogs.ExecuteAsync(take, cancellationToken)));
}
