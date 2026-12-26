using Clinic.Application.Common.Helpers;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Application.Features.Care.UseCases;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinic.API.Controllers;

/// <summary>
/// صف پذیرش — ورود به صف، حاضر کردن، صدای بعدی، ویزیت، غیبت و خواندن وضعیت.
/// بررسی مجوز داخل UseCase (<c>care.read</c>/<c>care.write</c>).
/// </summary>
[ApiController]
[Route("api/queue")]
[Authorize]
[Produces("application/json")]
public sealed class QueueController : ControllerBase
{
    private readonly EnqueueUseCase _enqueue;
    private readonly CheckInUseCase _checkIn;
    private readonly CallNextUseCase _callNext;
    private readonly StartConsultUseCase _start;
    private readonly FinishConsultUseCase _finish;
    private readonly MarkAbsentUseCase _absent;
    private readonly GetQueueUseCase _getQueue;

    public QueueController(EnqueueUseCase enqueue, CheckInUseCase checkIn, CallNextUseCase callNext,
        StartConsultUseCase start, FinishConsultUseCase finish, MarkAbsentUseCase absent,
        GetQueueUseCase getQueue)
    {
        _enqueue = enqueue;
        _checkIn = checkIn;
        _callNext = callNext;
        _start = start;
        _finish = finish;
        _absent = absent;
        _getQueue = getQueue;
    }

    [HttpPost("{doctorId:guid}/enqueue")]
    public async Task<IActionResult> Enqueue(Guid doctorId, [FromBody] EnqueueRequest request,
        CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Created(await _enqueue.ExecuteAsync(doctorId, request, cancellationToken)));

    [HttpPost("tickets/{id:guid}/checkin")]
    public async Task<IActionResult> CheckIn(Guid id, CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Success(await _checkIn.ExecuteAsync(id, cancellationToken)));

    [HttpPost("{doctorId:guid}/call-next")]
    public async Task<IActionResult> CallNext(Guid doctorId, CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Success(await _callNext.ExecuteAsync(doctorId, cancellationToken)));

    [HttpPost("tickets/{id:guid}/start")]
    public async Task<IActionResult> Start(Guid id, CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Success(await _start.ExecuteAsync(id, cancellationToken)));

    [HttpPost("tickets/{id:guid}/finish")]
    public async Task<IActionResult> Finish(Guid id, [FromBody] FinishRequest? request,
        CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Success(await _finish.ExecuteAsync(id, request?.ActualMinutes, cancellationToken)));

    [HttpPost("tickets/{id:guid}/absent")]
    public async Task<IActionResult> Absent(Guid id, CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Success(await _absent.ExecuteAsync(id, cancellationToken)));

    [HttpGet("{doctorId:guid}")]
    public async Task<IActionResult> State(Guid doctorId, CancellationToken cancellationToken)
        => Ok(ApiResponseHelper.Success(await _getQueue.ExecuteAsync(doctorId, cancellationToken)));

    public sealed class FinishRequest
    {
        public int? ActualMinutes { get; set; }
    }
}
