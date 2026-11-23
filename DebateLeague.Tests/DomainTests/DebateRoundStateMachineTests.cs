using DebateLeague.Domain.Entities;
using DebateLeague.Domain.Enums;
using DebateLeague.Domain.Exceptions;

namespace DebateLeague.Tests.DomainTests;

public class DebateRoundStateMachineTests
{
    private static readonly DateTime Now = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(-60, 60, DebateStatus.Active)]    // started a minute ago
    [InlineData(3, 60, DebateStatus.Active)]      // starts within the 5 s grace period
    [InlineData(60, 120, DebateStatus.Upcoming)]  // starts in a minute
    [InlineData(-120, -60, DebateStatus.Closed)]  // already over
    public void Create_DerivesInitialStatusFromDates(int startOffsetSeconds, int endOffsetSeconds, DebateStatus expected)
    {
        var debate = DebateRound.Create("t", Now.AddSeconds(startOffsetSeconds), Now.AddSeconds(endOffsetSeconds), 1, Now);

        Assert.Equal(expected, debate.Status);
    }

    [Fact]
    public void Create_WithEndBeforeStart_Throws()
    {
        Assert.Throws<DomainException>(() => DebateRound.Create("t", Now, Now.AddSeconds(-1), 1, Now));
    }

    [Fact]
    public void ActiveDebate_CanBeQueued_AndQueueingTwiceIsANoOp()
    {
        var debate = Active();

        debate.MarkAwaitingEvaluation();
        debate.MarkAwaitingEvaluation();

        Assert.Equal(DebateStatus.AwaitingEvaluation, debate.Status);
    }

    [Theory]
    [InlineData(DebateStatus.Upcoming)]
    [InlineData(DebateStatus.Closed)]
    [InlineData(DebateStatus.Evaluating)]
    [InlineData(DebateStatus.Evaluated)]
    public void MarkAwaitingEvaluation_FromNonActiveStatus_Throws(DebateStatus status)
    {
        var debate = Active();
        Force(debate, status);

        Assert.Throws<ConflictException>(debate.MarkAwaitingEvaluation);
    }

    [Fact]
    public void CompleteEvaluation_OnlyFromEvaluating()
    {
        var debate = Active();
        Assert.Throws<ConflictException>(debate.CompleteEvaluation);

        Force(debate, DebateStatus.Evaluating);
        debate.CompleteEvaluation();

        Assert.Equal(DebateStatus.Evaluated, debate.Status);
    }

    [Fact]
    public void Close_IsNotAllowedOnceEvaluated()
    {
        var debate = Active();
        Force(debate, DebateStatus.Evaluated);

        Assert.Throws<ConflictException>(debate.Close);
    }

    // Status has a private setter on purpose; tests put a debate in any state through reflection.
    private static void Force(DebateRound debate, DebateStatus status) =>
        typeof(DebateRound).GetProperty(nameof(DebateRound.Status))!.SetValue(debate, status);

    [Fact]
    public void Activate_MovesUpcomingToActive_AndIsANoOpOtherwise()
    {
        var upcoming = DebateRound.Create("t", Now.AddMinutes(5), Now.AddHours(1), 1, Now);
        upcoming.Activate();
        Assert.Equal(DebateStatus.Active, upcoming.Status);

        var closed = Active();
        Force(closed, DebateStatus.Closed);
        closed.Activate();
        Assert.Equal(DebateStatus.Closed, closed.Status);
    }

    [Theory]
    [InlineData(DebateStatus.AwaitingEvaluation)]
    [InlineData(DebateStatus.Evaluating)]
    [InlineData(DebateStatus.Evaluated)]
    [InlineData(DebateStatus.Closed)]
    public void Reschedule_AfterTheDebateIsOver_Throws(DebateStatus status)
    {
        var debate = Active();
        Force(debate, status);

        Assert.Throws<ConflictException>(() => debate.Reschedule("new", Now, Now.AddHours(1)));
    }

    [Fact]
    public void Reschedule_RejectsEndBeforeStart_AndKeepsTheStatus()
    {
        var debate = Active();

        Assert.Throws<DomainException>(() => debate.Reschedule("new", Now, Now.AddSeconds(-1)));
        Assert.Equal(DebateStatus.Active, debate.Status);
        Assert.Equal("t", debate.Topic);
    }

    [Fact]
    public void Reschedule_UpdatesTopicAndDates()
    {
        var debate = Active();

        debate.Reschedule("new topic", Now, Now.AddDays(1));

        Assert.Equal(("new topic", Now, Now.AddDays(1)), (debate.Topic, debate.StartDate, debate.EndDate));
    }

    private static DebateRound Active() => DebateRound.Create("t", Now.AddMinutes(-1), Now.AddHours(1), 1, Now);
}
