using Clinic.Core.Common;
using Clinic.Core.Exceptions;

namespace Clinic.Core.Features.Care.Entities;

/// <summary>وضعیت‌های یک تیکت صف.</summary>
public static class QueueTicketStatuses
{
    public const string Waiting = "waiting";
    public const string Called = "called";
    public const string InConsult = "inConsult";
    public const string Done = "done";
    public const string NoShow = "noShow";
    public const string Cancelled = "cancelled";

    public static readonly IReadOnlyCollection<string> Active = new[] { Waiting, Called, InConsult };

    public static bool IsValid(string? status) =>
        status is Waiting or Called or InConsult or Done or NoShow or Cancelled;
}

/// <summary>
/// تیکت صف پذیرش. حضوری و آنلاین در یک صف مرتب (شمارهٔ روزانه به‌ازای پزشک).
///
/// <para>
/// ⚠️ ترتیب صف بر اساس <see cref="QueueNumber"/> است؛ «حاضر شدن»
/// (<see cref="IsArrived"/>) شرط صدا زدن است. غیبت تا دو بار به آخر صف برمی‌گردد
/// و بار سوم noShow می‌شود (قاعدهٔ auto-defer).
/// </para>
/// </summary>
public sealed class QueueTicket : BaseEntity
{
    public const int MaxDefers = 2;

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid DoctorId { get; private set; }
    public Guid PatientId { get; private set; }
    public Guid? AppointmentId { get; private set; }
    public DateTime ServiceDate { get; private set; }
    public int QueueNumber { get; private set; }
    public string Status { get; private set; } = QueueTicketStatuses.Waiting;
    public string Source { get; private set; } = ClinicAppointmentSources.WalkIn;
    public bool IsArrived { get; private set; }
    public int DeferCount { get; private set; }
    public int? PredictedMinutes { get; private set; }
    public int? ActualMinutes { get; private set; }
    /// <summary>لحظهٔ شروع ویزیت (UTC)؛ مبنای تایمر زنده و محاسبهٔ مدت واقعی سمت سرور.</summary>
    public DateTime? StartedAtUtc { get; private set; }

    private QueueTicket() { } // EF

    public static QueueTicket Create(Guid doctorId, Guid patientId, Guid? appointmentId,
        DateTime serviceDate, int queueNumber, string? source, bool arrived, int? predictedMinutes,
        DateTime nowUtc)
    {
        if (doctorId == Guid.Empty || patientId == Guid.Empty)
            throw new AppValidationException("پزشک یا بیمار تیکت نامعتبر است.");
        if (queueNumber < 1)
            throw new AppValidationException("شمارهٔ صف نامعتبر است.");

        var normalizedSource = source is ClinicAppointmentSources.Online
            ? ClinicAppointmentSources.Online
            : ClinicAppointmentSources.WalkIn;

        return new QueueTicket
        {
            DoctorId = doctorId,
            PatientId = patientId,
            AppointmentId = appointmentId,
            ServiceDate = serviceDate.Date,
            QueueNumber = queueNumber,
            // حضوری از ابتدا حاضر است؛ آنلاین منتظر «حاضر شدن» می‌ماند.
            IsArrived = normalizedSource == ClinicAppointmentSources.WalkIn || arrived,
            Source = normalizedSource,
            PredictedMinutes = predictedMinutes is > 0 and <= 240 ? predictedMinutes : null,
            Status = QueueTicketStatuses.Waiting,
            CreatedAt = nowUtc,
        };
    }

    public void MarkArrived(DateTime nowUtc)
    {
        if (Status is QueueTicketStatuses.Done or QueueTicketStatuses.Cancelled or QueueTicketStatuses.NoShow)
            throw new DomainException("این تیکت دیگر قابل تغییر نیست.");
        IsArrived = true;
        UpdatedAt = nowUtc;
    }

    /// <summary>صدا زدن: فقط تیکت در انتظار و حاضر.</summary>
    public void Call(DateTime nowUtc)
    {
        if (Status != QueueTicketStatuses.Waiting)
            throw new DomainException("فقط تیکت در انتظار قابل صدا زدن است.");
        if (!IsArrived)
            throw new DomainException("بیمار هنوز حاضر نشده است.");
        Status = QueueTicketStatuses.Called;
        UpdatedAt = nowUtc;
    }

    public void StartConsultation(DateTime nowUtc)
    {
        if (Status != QueueTicketStatuses.Called)
            throw new DomainException("برای شروع ویزیت باید بیمار صدا زده شده باشد.");
        Status = QueueTicketStatuses.InConsult;
        StartedAtUtc = nowUtc;
        UpdatedAt = nowUtc;
    }

    public void FinishConsultation(int? actualMinutes, DateTime nowUtc)
    {
        if (Status is not (QueueTicketStatuses.Called or QueueTicketStatuses.InConsult))
            throw new DomainException("وضعیت تیکت برای پایان معتبر نیست.");
        if (actualMinutes is { } m && (m < 0 || m > 600))
            throw new AppValidationException("مدت نامعتبر است.");
        // مدت واقعی: اگر کلاینت نفرستاده باشد، سمت سرور از لحظهٔ شروع محاسبه می‌شود.
        if (actualMinutes is null && StartedAtUtc is { } started)
        {
            var computed = (int)Math.Round((nowUtc - started).TotalMinutes);
            actualMinutes = Math.Clamp(computed, 0, 600);
        }
        ActualMinutes = actualMinutes;
        Status = QueueTicketStatuses.Done;
        UpdatedAt = nowUtc;
    }

    /// <summary>
    /// غیبت بیمار صدا زده‌شده: تا دو بار به آخر صف (وضعیت waiting) برمی‌گردد و
    /// بار سوم noShow می‌شود.
    /// </summary>
    public void MarkAbsent(DateTime nowUtc)
    {
        if (Status != QueueTicketStatuses.Called)
            throw new DomainException("فقط تیکت صدا زده‌شده غیبت ثبت می‌کند.");
        DeferCount += 1;
        Status = DeferCount >= MaxDefers ? QueueTicketStatuses.NoShow : QueueTicketStatuses.Waiting;
        UpdatedAt = nowUtc;
    }

    public void Cancel(DateTime nowUtc)
    {
        if (Status is QueueTicketStatuses.Done or QueueTicketStatuses.Cancelled)
            return;
        Status = QueueTicketStatuses.Cancelled;
        UpdatedAt = nowUtc;
    }

    /// <summary>صف (شمارهٔ یکتای روزانهٔ پزشک) از روی تیکت‌های فعال ساخته می‌شود.</summary>
    public static int NextQueueNumber(IReadOnlyCollection<QueueTicket> sameDay) =>
        sameDay.Count == 0 ? 1 : sameDay.Max(t => t.QueueNumber) + 1;
}
