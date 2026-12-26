using Clinic.Core.Common;
using Clinic.Core.Exceptions;

namespace Clinic.Core.Features.Care.Entities;

/// <summary>وضعیت‌های نوبت — چرخهٔ عمر کامل یک نوبت.</summary>
public static class ClinicAppointmentStatuses
{
    /// <summary>رزرو آنلاین انجام شده ولی پرداخت بیعانه هنوز تأیید نشده است.</summary>
    public const string PendingPayment = "pendingPayment";
    public const string Booked = "booked";
    public const string Confirmed = "confirmed";
    public const string Completed = "completed";
    public const string Cancelled = "cancelled";
    public const string NoShow = "noShow";

    /// <summary>وضعیت‌هایی که زمان پزشک را اشغال می‌کنند (برای بررسی تداخل).</summary>
    public static readonly IReadOnlyCollection<string> Blocking = new[]
    {
        PendingPayment, Booked, Confirmed, Completed,
    };

    public static bool IsValid(string? status) =>
        status is PendingPayment or Booked or Confirmed or Completed or Cancelled or NoShow;
}

/// <summary>منبع ثبت نوبت.</summary>
public static class ClinicAppointmentSources
{
    public const string Online = "online";
    public const string WalkIn = "walkIn";
}

/// <summary>
/// نوبت کلینیک.
///
/// <para>
/// ⚠️ محدودهٔ زمانی به دو شکل نگه داشته می‌شود: <see cref="StartAtUtc"/> و
/// <see cref="EndAtUtc"/> (UTC، برای بررسی تداخل و مرتب‌سازی) و
/// <see cref="VisitDate"/> (تاریخ محلی کلینیک، برای فهرست روزانه). با یک ستون
/// تنها، یا فهرست روزانه درست نمی‌شود یا تداخل اشتباه محاسبه می‌شود.
/// </para>
///
/// <para>
/// ⚠️ hold بدون Redis: وضعیت <c>pendingPayment</c> + <see cref="ExpiresAt"/>؛
/// سرویس زمان‌بندی‌شده نوبت‌های منقضی را آزاد می‌کند.
/// </para>
/// </summary>
public sealed class ClinicAppointment : BaseEntity
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid DoctorId { get; private set; }
    public Guid PatientId { get; private set; }
    public Guid? ServiceId { get; private set; }
    public DateTime StartAtUtc { get; private set; }
    public DateTime EndAtUtc { get; private set; }
    public DateTime VisitDate { get; private set; }
    public string Status { get; private set; } = ClinicAppointmentStatuses.Booked;
    public string Source { get; private set; } = ClinicAppointmentSources.WalkIn;
    public decimal Fee { get; private set; }
    public decimal DepositAmount { get; private set; }
    public decimal PaidAmount { get; private set; }
    public DateTime? ExpiresAt { get; private set; }
    public Guid? CreatedByUserId { get; private set; }
    public string? Note { get; private set; }

    private ClinicAppointment() { } // EF

    public static ClinicAppointment Create(Guid doctorId, Guid patientId, Guid? serviceId,
        DateTime startAtUtc, DateTime endAtUtc, string? status, string? source, decimal fee,
        decimal depositAmount, DateTime? expiresAt, Guid? createdByUserId, string? note,
        DateTime nowUtc)
    {
        if (doctorId == Guid.Empty || patientId == Guid.Empty)
            throw new AppValidationException("پزشک یا بیمار نوبت نامعتبر است.");

        if (startAtUtc.Kind != DateTimeKind.Utc || endAtUtc.Kind != DateTimeKind.Utc)
            throw new AppValidationException("زمان نوبت باید UTC باشد.");

        if (endAtUtc <= startAtUtc)
            throw new AppValidationException("پایان نوبت باید بعد از شروع آن باشد.");

        if (startAtUtc <= nowUtc)
            throw new AppValidationException("زمان نوبت باید در آینده باشد.");

        var normalizedStatus = status ?? ClinicAppointmentStatuses.Booked;
        if (!ClinicAppointmentStatuses.IsValid(normalizedStatus))
            throw new AppValidationException("وضعیت نوبت نامعتبر است.");

        var normalizedSource = source is ClinicAppointmentSources.Online
            ? ClinicAppointmentSources.Online
            : ClinicAppointmentSources.WalkIn;

        if (fee < 0 || depositAmount < 0 || depositAmount > fee)
            throw new AppValidationException("مبلغ نوبت یا بیعانه نامعتبر است.");

        return new ClinicAppointment
        {
            DoctorId = doctorId,
            PatientId = patientId,
            ServiceId = serviceId,
            StartAtUtc = startAtUtc,
            EndAtUtc = endAtUtc,
            VisitDate = startAtUtc.Date,
            Status = normalizedStatus,
            Source = normalizedSource,
            Fee = fee,
            DepositAmount = depositAmount,
            /* فقط رزرو آنلاینِ پرداخت‌نشده باید منقضی شود. */
            ExpiresAt = normalizedStatus == ClinicAppointmentStatuses.PendingPayment
                ? expiresAt ?? nowUtc.AddMinutes(15)
                : null,
            CreatedByUserId = createdByUserId,
            Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
            CreatedAt = nowUtc,
        };
    }

    public void ConfirmPayment(decimal amount, DateTime nowUtc)
    {
        if (Status != ClinicAppointmentStatuses.PendingPayment)
            throw new DomainException("این نوبت در انتظار پرداخت نیست.");

        PaidAmount += amount;
        Status = ClinicAppointmentStatuses.Booked;
        ExpiresAt = null;
        UpdatedAt = nowUtc;
    }

    public void MarkPaid(decimal amount, DateTime nowUtc)
    {
        if (Status is ClinicAppointmentStatuses.Cancelled)
            throw new DomainException("نوبت لغوشده قابل تغییر نیست.");

        PaidAmount += amount;
        UpdatedAt = nowUtc;
    }

    public void CheckIn(DateTime nowUtc) => SetStatus(ClinicAppointmentStatuses.Confirmed, nowUtc);

    public void Complete(DateTime nowUtc) => SetStatus(ClinicAppointmentStatuses.Completed, nowUtc);

    public void MarkNoShow(DateTime nowUtc) => SetStatus(ClinicAppointmentStatuses.NoShow, nowUtc);

    public void Cancel(DateTime nowUtc)
    {
        if (Status == ClinicAppointmentStatuses.Completed)
            throw new DomainException("نوبت انجام‌شده قابل لغو نیست.");

        if (Status == ClinicAppointmentStatuses.Cancelled)
            return;

        Status = ClinicAppointmentStatuses.Cancelled;
        ExpiresAt = null;
        UpdatedAt = nowUtc;
    }

    /// <summary>آزادسازی نوبتی که بیعانه‌اش تا مهلت پرداخت نشد.</summary>
    public void Expire(DateTime nowUtc) => Cancel(nowUtc);

    /// <summary>
    /// تغییر زمان نوبت به اسلات جدید. فقط نوبت فعال (نه لغو/غیبت/انجام‌شده) و
    /// زمان جدید باید در آینده باشد. اعتبار «آزاد بودن اسلات» در UseCase انجام می‌شود.
    /// </summary>
    public void Reschedule(DateTime startAtUtc, DateTime endAtUtc, DateTime nowUtc)
    {
        if (Status is ClinicAppointmentStatuses.Cancelled
                    or ClinicAppointmentStatuses.NoShow
                    or ClinicAppointmentStatuses.Completed)
            throw new DomainException("این نوبت قابل تغییر زمان نیست.");

        if (startAtUtc.Kind != DateTimeKind.Utc || endAtUtc.Kind != DateTimeKind.Utc)
            throw new AppValidationException("زمان نوبت باید UTC باشد.");
        if (endAtUtc <= startAtUtc)
            throw new AppValidationException("پایان نوبت باید بعد از شروع آن باشد.");
        if (startAtUtc <= nowUtc)
            throw new AppValidationException("زمان جدید نوبت باید در آینده باشد.");

        var duration = EndAtUtc - StartAtUtc;
        StartAtUtc = startAtUtc;
        EndAtUtc = startAtUtc + (duration > TimeSpan.Zero ? duration : TimeSpan.FromMinutes(15));
        VisitDate = startAtUtc.Date;
        ExpiresAt = null;
        UpdatedAt = nowUtc;
    }

    public bool BlocksDoctorTime => ClinicAppointmentStatuses.Blocking.Contains(Status);

    /// <summary>ثبت/جایگزینی یادداشت نوبت (مثل دلیل لغو).</summary>
    public void RecordNote(string? note)
    {
        Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
    }

    private void SetStatus(string status, DateTime nowUtc)
    {
        if (Status is ClinicAppointmentStatuses.Cancelled or ClinicAppointmentStatuses.NoShow)
            throw new DomainException("نوبت لغوشده یا غایب قابل تغییر نیست.");

        Status = status;
        ExpiresAt = null;
        UpdatedAt = nowUtc;
    }
}
