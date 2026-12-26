using Clinic.Core.Common;
using Clinic.Core.Exceptions;

namespace Clinic.Core.Features.Care.Entities;

/// <summary>وضعیت‌های یک رکورد لیست انتظار.</summary>
public static class WaitlistStatuses
{
    public const string Waiting = "waiting";
    public const string Notified = "notified";
    public const string Scheduled = "scheduled";
    public const string Cancelled = "cancelled";

    public static readonly IReadOnlyCollection<string> Active = new[] { Waiting, Notified };

    public static bool IsValid(string? status) =>
        status is Waiting or Notified or Scheduled or Cancelled;
}

/// <summary>
/// لیست انتظار (waitlist): بیمار وقتی اسلات آزاد نیست، برای یک پزشک/تاریخ دلخواه
/// در صف انتظار می‌نشیند تا هنگام آزاد شدن اسلات مطلع/نوبت‌دهی شود.
/// </summary>
public sealed class WaitlistEntry : BaseEntity
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid PatientId { get; private set; }
    public Guid DoctorId { get; private set; }
    public Guid? ServiceId { get; private set; }
    public DateTime PreferredDateUtc { get; private set; }
    public string Status { get; private set; } = WaitlistStatuses.Waiting;
    public string? Note { get; private set; }

    private WaitlistEntry() { } // EF

    public static WaitlistEntry Create(Guid patientId, Guid doctorId, Guid? serviceId,
        DateTime preferredDateUtc, string? note, DateTime nowUtc)
    {
        if (patientId == Guid.Empty || doctorId == Guid.Empty)
            throw new AppValidationException("بیمار یا پزشک لیست انتظار نامعتبر است.");
        if (preferredDateUtc < nowUtc.AddDays(-1))
            throw new AppValidationException("تاریخ دلخواه نمی‌تواند در گذشته باشد.");

        return new WaitlistEntry
        {
            PatientId = patientId,
            DoctorId = doctorId,
            ServiceId = serviceId,
            PreferredDateUtc = preferredDateUtc.Date,
            Status = WaitlistStatuses.Waiting,
            Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
            CreatedAt = nowUtc,
        };
    }

    public void MarkNotified(DateTime nowUtc)
    {
        if (Status != WaitlistStatuses.Waiting)
            throw new DomainException("فقط رکورد در انتظار قابل اطلاع‌رسانی است.");
        Status = WaitlistStatuses.Notified;
        UpdatedAt = nowUtc;
    }

    public void MarkScheduled(DateTime nowUtc)
    {
        if (Status is WaitlistStatuses.Scheduled or WaitlistStatuses.Cancelled)
            throw new DomainException("این رکورد بسته شده است.");
        Status = WaitlistStatuses.Scheduled;
        UpdatedAt = nowUtc;
    }

    public void Cancel(DateTime nowUtc)
    {
        if (Status is WaitlistStatuses.Cancelled) return;
        Status = WaitlistStatuses.Cancelled;
        UpdatedAt = nowUtc;
    }
}

/// <summary>نمای لیست انتظار با نام بیمار/پزشک (برای فهرست).</summary>
public sealed record WaitlistView(Guid Id, Guid PatientId, string PatientName, Guid DoctorId,
    string DoctorName, DateTime PreferredDateUtc, string Status, string? Note, DateTime CreatedAt);
