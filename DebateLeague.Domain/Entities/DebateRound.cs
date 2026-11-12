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

    /// <summary>
    /// Legacy: PUT /api/Debate/{id} lets the group owner set any status. Phase 3 removes this
    /// ability [API change]; until then it is kept so existing behavior doesn't change.
    /// </summary>
    public void OverrideStatusByOwner(DebateStatus status) => Status = status;

    private void EnsureStatus(DebateStatus expected, string action)
    {
        if (Status != expected)
            throw new ConflictException($"Debate {Id} cannot {action} while {Status} (must be {expected}).");
    }
}