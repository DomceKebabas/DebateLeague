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
        debate.OverrideStatusByOwner(status);

        Assert.Throws<ConflictException>(debate.MarkAwaitingEvaluation);
    }

    [Fact]
    public void CompleteEvaluation_OnlyFromEvaluating()
    {
        var debate = Active();
        Assert.Throws<ConflictException>(debate.CompleteEvaluation);

        debate.OverrideStatusByOwner(DebateStatus.Evaluating);
        debate.CompleteEvaluation();

        Assert.Equal(DebateStatus.Evaluated, debate.Status);
    }

    [Fact]
    public void Close_IsNotAllowedOnceEvaluated()
    {
        var debate = Active();
        debate.OverrideStatusByOwner(DebateStatus.Evaluated);

        Assert.Throws<ConflictException>(debate.Close);
    }

    private static DebateRound Active() => DebateRound.Create("t", Now.AddMinutes(-1), Now.AddHours(1), 1, Now);
}
