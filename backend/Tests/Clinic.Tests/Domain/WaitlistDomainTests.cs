using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Exceptions;

namespace Clinic.Tests.Domain;

/// <summary>رفتار دامنهٔ لیست انتظار (قفل رگرسیون).</summary>
public sealed class WaitlistDomainTests
{
    private static readonly DateTime Now = new(2026, 12, 15, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Create_sets_waiting_and_truncates_note()
    {
        var entry = WaitlistEntry.Create(Guid.NewGuid(), Guid.NewGuid(), null,
            Now.AddDays(3), "  یادداشت  ", Now);

        Assert.Equal(WaitlistStatuses.Waiting, entry.Status);
        Assert.Equal("یادداشت", entry.Note);
        Assert.Equal(Now.AddDays(3).Date, entry.PreferredDateUtc);
    }

    [Fact]
    public void Create_rejects_past_date()
    {
        Assert.Throws<AppValidationException>(() =>
            WaitlistEntry.Create(Guid.NewGuid(), Guid.NewGuid(), null, Now.AddDays(-5), null, Now));
    }

    [Fact]
    public void Create_requires_patient_and_doctor()
    {
        Assert.Throws<AppValidationException>(() =>
            WaitlistEntry.Create(Guid.Empty, Guid.NewGuid(), null, Now.AddDays(1), null, Now));
    }

    [Fact]
    public void Notify_then_schedule_transitions_are_valid()
    {
        var entry = WaitlistEntry.Create(Guid.NewGuid(), Guid.NewGuid(), null, Now.AddDays(2), null, Now);
        entry.MarkNotified(Now);
        Assert.Equal(WaitlistStatuses.Notified, entry.Status);
        entry.MarkScheduled(Now);
        Assert.Equal(WaitlistStatuses.Scheduled, entry.Status);
    }

    [Fact]
    public void Cannot_notify_a_scheduled_record()
    {
        var entry = WaitlistEntry.Create(Guid.NewGuid(), Guid.NewGuid(), null, Now.AddDays(2), null, Now);
        entry.MarkScheduled(Now);
        Assert.Throws<DomainException>(() => entry.MarkNotified(Now));
    }
}
