using Clinic.Core.Common;
using Clinic.Core.Exceptions;

namespace Clinic.Core.Features.Care.Entities;

/// <summary>تاریخچهٔ تغییر وضعیت تیکت صف (برای ردیابی و نمایشگر سالن).</summary>
public sealed class QueueEvent : BaseEntity
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid TicketId { get; private set; }
    public string FromStatus { get; private set; } = string.Empty;
    public string ToStatus { get; private set; } = string.Empty;
    public string? Note { get; private set; }
    public Guid? ByUserId { get; private set; }

    private QueueEvent() { } // EF

    public static QueueEvent Create(Guid ticketId, string fromStatus, string toStatus,
        string? note, Guid? byUserId, DateTime nowUtc)
    {
        if (ticketId == Guid.Empty)
            throw new AppValidationException("تیکت رویداد نامعتبر است.");
        if (!QueueTicketStatuses.IsValid(toStatus))
            throw new AppValidationException("وضعیت مقصد نامعتبر است.");

        return new QueueEvent
        {
            TicketId = ticketId,
            FromStatus = fromStatus,
            ToStatus = toStatus,
            Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
            ByUserId = byUserId,
            CreatedAt = nowUtc,
        };
    }
}
