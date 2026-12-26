using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Entities;

namespace Clinic.Tests.Domain;

/// <summary>قواعد دامنهٔ صف: شمارهٔ روزانه، شرط حاضر بودن، و auto-defer.</summary>
public class QueueDomainTests
{
    private static readonly DateTime Now = new(2026, 12, 13, 9, 0, 0, DateTimeKind.Utc);

    private static QueueTicket Ticket(string source, bool arrived = false) =>
        QueueTicket.Create(Guid.NewGuid(), Guid.NewGuid(), null, Now, 1, source, arrived, 10, Now);

    [Fact]
    public void NextQueueNumber_EmptyIsOne() =>
        Assert.Equal(1, QueueTicket.NextQueueNumber(Array.Empty<QueueTicket>()));

    [Fact]
    public void NextQueueNumber_IsMaxPlusOne()
    {
        var tickets = new[]
        {
            QueueTicket.Create(Guid.NewGuid(), Guid.NewGuid(), null, Now, 3, "walkIn", true, null, Now),
            QueueTicket.Create(Guid.NewGuid(), Guid.NewGuid(), null, Now, 5, "walkIn", true, null, Now),
        };
        Assert.Equal(6, QueueTicket.NextQueueNumber(tickets));
    }

    [Fact]
    public void WalkIn_StartsArrived_OnlineDoesNot()
    {
        Assert.True(Ticket("walkIn").IsArrived);
        Assert.False(Ticket("online").IsArrived);
    }

    [Fact]
    public void Call_RequiresArrived()
    {
        var ticket = Ticket("online"); // not arrived
        Assert.Throws<DomainException>(() => ticket.Call(Now));
    }

    [Fact]
    public void FullHappyPath_WaitingCalledInConsultDone()
    {
        var ticket = Ticket("walkIn");
        ticket.Call(Now);
        Assert.Equal(QueueTicketStatuses.Called, ticket.Status);
        ticket.StartConsultation(Now);
        Assert.Equal(QueueTicketStatuses.InConsult, ticket.Status);
        ticket.FinishConsultation(12, Now);
        Assert.Equal(QueueTicketStatuses.Done, ticket.Status);
        Assert.Equal(12, ticket.ActualMinutes);
    }

    [Fact]
    public void MarkAbsent_DefersWithinLimit_NoShowAfterTwo()
    {
        var ticket = Ticket("walkIn");
        ticket.Call(Now);
        ticket.MarkAbsent(Now);
        Assert.Equal(QueueTicketStatuses.Waiting, ticket.Status); // defer 1
        Assert.Equal(1, ticket.DeferCount);

        ticket.Call(Now);
        ticket.MarkAbsent(Now);
        Assert.Equal(QueueTicketStatuses.NoShow, ticket.Status); // second absence
        Assert.Equal(2, ticket.DeferCount);
    }

    [Fact]
    public void Finish_RejectsWrongState()
    {
        var ticket = Ticket("walkIn"); // waiting
        Assert.Throws<DomainException>(() => ticket.FinishConsultation(5, Now));
    }
}
