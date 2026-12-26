using Clinic.Core.Features.Care.Entities;
using Xunit;

namespace Clinic.Tests.Domain;

/// <summary>
/// رگرسیون تایمر ویزیت: ثبت لحظهٔ شروع و محاسبهٔ مدت واقعی سمت سرور
/// (بدون اتکا به مقدار ارسالی کلاینت).
/// </summary>
public sealed class ConsultTimerDomainTests
{
    private static readonly Guid DoctorId = Guid.NewGuid();
    private static readonly Guid PatientId = Guid.NewGuid();

    private static QueueTicket NewTicket(DateTime nowUtc) =>
        QueueTicket.Create(DoctorId, PatientId, null, nowUtc, 1, null, true, 15, nowUtc);

    [Fact]
    public void Start_sets_started_at_and_in_consult()
    {
        var t0 = new DateTime(2026, 1, 1, 9, 0, 0, DateTimeKind.Utc);
        var ticket = NewTicket(t0);

        ticket.Call(t0);
        ticket.StartConsultation(t0.AddMinutes(1));

        Assert.Equal(QueueTicketStatuses.InConsult, ticket.Status);
        Assert.NotNull(ticket.StartedAtUtc);
        Assert.Equal(t0.AddMinutes(1), ticket.StartedAtUtc);
    }

    [Fact]
    public void Finish_computes_actual_minutes_from_start_when_not_provided()
    {
        var t0 = new DateTime(2026, 1, 1, 9, 0, 0, DateTimeKind.Utc);
        var ticket = NewTicket(t0);

        ticket.Call(t0);
        ticket.StartConsultation(t0);
        ticket.FinishConsultation(null, t0.AddMinutes(12));

        Assert.Equal(QueueTicketStatuses.Done, ticket.Status);
        Assert.Equal(12, ticket.ActualMinutes);
    }

    [Fact]
    public void Finish_prefers_client_value_when_provided()
    {
        var t0 = new DateTime(2026, 1, 1, 9, 0, 0, DateTimeKind.Utc);
        var ticket = NewTicket(t0);

        ticket.Call(t0);
        ticket.StartConsultation(t0);
        ticket.FinishConsultation(7, t0.AddMinutes(20));

        Assert.Equal(7, ticket.ActualMinutes);
    }

    [Fact]
    public void Finish_without_start_keeps_null_actual()
    {
        var t0 = new DateTime(2026, 1, 1, 9, 0, 0, DateTimeKind.Utc);
        var ticket = NewTicket(t0);

        ticket.Call(t0);
        // پایان مستقیم از حالت Called (بدون شروع) → مدت محاسبه نمی‌شود.
        ticket.FinishConsultation(null, t0.AddMinutes(5));

        Assert.Equal(QueueTicketStatuses.Done, ticket.Status);
        Assert.Null(ticket.ActualMinutes);
    }
}
