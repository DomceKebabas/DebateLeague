using DebateLeague.Domain.Enums;
using DebateLeague.Domain.Exceptions;

namespace DebateLeague.Domain.Entities;

public class DebateRound
{
    /// <summary>A debate whose start is at most this far in the future counts as already started.</summary>
    public static readonly TimeSpan StartGracePeriod = TimeSpan.FromSeconds(5);

    public int Id { get; set; }
    public string Topic { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }

    /// <summary>
    /// Changes only through the transition methods below (state machine in DebateStatus docs).
    /// The evaluation worker's atomic claim (AwaitingEvaluation → Evaluating) is a single
    /// conditional UPDATE in DebateEvaluationService, so two workers can never both win it.
    /// </summary>
    public DebateStatus Status { get; private set; }
    public int GroupId { get; set; }

    public Group Group { get; set; } =  null!;

    /// <summary>Creates a debate whose initial status follows from its dates (UTC).</summary>
    public static DebateRound Create(string topic, DateTime startUtc, DateTime endUtc, int groupId, DateTime nowUtc)
    {
        if (endUtc <= startUtc)
            throw new DomainException("End date must be after start date.");

        var status = startUtc > nowUtc + StartGracePeriod ? DebateStatus.Upcoming
            : endUtc > nowUtc ? DebateStatus.Active
            : DebateStatus.Closed;

        return new DebateRound
        {
            Topic = topic,
            StartDate = startUtc,
            EndDate = endUtc,
            GroupId = groupId,
            Status = status
        };
    }

    /// <summary>All arguments are in, or time ran out: queue the debate for evaluation.</summary>
    public void MarkAwaitingEvaluation()
    {
        if (Status == DebateStatus.AwaitingEvaluation) return; // already queued
        EnsureStatus(DebateStatus.Active, "queue it for evaluation");
        Status = DebateStatus.AwaitingEvaluation;
    }

    /// <summary>The worker stored the results.</summary>
    public void CompleteEvaluation()
    {
        EnsureStatus(DebateStatus.Evaluating, "complete its evaluation");
        Status = DebateStatus.Evaluated;
    }

    /// <summary>Ends a debate without a result (e.g. it expired with no arguments).</summary>
    public void Close()
    {
        if (Status is not (DebateStatus.Active or DebateStatus.Evaluating))
            throw new ConflictException($"Debate {Id} cannot be closed while {Status}.");
        Status = DebateStatus.Closed;
    }

    /// <summary>The start date has arrived: an Upcoming debate becomes Active. No-op if already started.</summary>
    public void Activate()
    {
        if (Status != DebateStatus.Upcoming) return;
        Status = DebateStatus.Active;
    }

    /// <summary>
    /// Changes the topic and dates. Only allowed before the debate is over (Upcoming or Active).
    /// The status is never set directly: it follows from the dates and the game flow.
    /// </summary>
    public void Reschedule(string? topic, DateTime startUtc, DateTime endUtc)
    {
        if (Status is not (DebateStatus.Upcoming or DebateStatus.Active))
            throw new ConflictException($"Debate {Id} can no longer be edited while {Status}.");
        if (endUtc <= startUtc)
            throw new DomainException("End date must be after start date.");

        if (!string.IsNullOrWhiteSpace(topic))
            Topic = topic;
        StartDate = startUtc;
        EndDate = endUtc;
    }

    private void EnsureStatus(DebateStatus expected, string action)
    {
        if (Status != expected)
            throw new ConflictException($"Debate {Id} cannot {action} while {Status} (must be {expected}).");
    }
}