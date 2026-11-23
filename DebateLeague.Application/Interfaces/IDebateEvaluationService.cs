using DebateLeague.Application.DTOs.Evaluation;

namespace DebateLeague.Application.Interfaces;

public enum EvaluationRequestResult
{
    /// <summary>The debate is queued (or was already queued / being evaluated).</summary>
    Queued,
    NotFound,
    /// <summary>Only the group owner can request an evaluation.</summary>
    Forbidden,
    /// <summary>The debate hasn't started, was closed without arguments, or has no arguments yet.</summary>
    NotReady,
    AlreadyEvaluated
}

/// <summary>
/// Evaluation pipeline (decision D3). Evaluation happens in exactly one place,
/// <see cref="TryEvaluateAsync"/>, which only the background worker calls.
/// </summary>
public interface IDebateEvaluationService
{
    /// <summary>
    /// Atomically claims a debate in AwaitingEvaluation, scores it, and stores the team result,
    /// individual evaluations and player stats in one SaveChanges. Returns false if the debate
    /// wasn't claimable (another run got it, or it isn't queued). On failure the debate goes back
    /// to AwaitingEvaluation for a retry and the exception is rethrown.
    /// </summary>
    Task<bool> TryEvaluateAsync(int debateId, CancellationToken ct = default);

    /// <summary>Owner-initiated "evaluate now": queues an active debate that has arguments.</summary>
    Task<EvaluationRequestResult> RequestEvaluationAsync(int debateId, string requesterId);

    /// <summary>Moves expired Active debates to AwaitingEvaluation (or Closed if nobody argued).</summary>
    Task<int> QueueExpiredDebatesAsync(CancellationToken ct = default);

    /// <summary>IDs of debates waiting for evaluation, oldest first.</summary>
    Task<IReadOnlyList<int>> GetQueuedDebateIdsAsync(CancellationToken ct = default);

    /// <summary>
    /// Returns debates left in Evaluating by a crash back to AwaitingEvaluation.
    /// Call once at worker startup (single-instance deployment, decision D15).
    /// </summary>
    Task<int> RecoverInterruptedAsync(CancellationToken ct = default);

    Task<IndividualEvaluationReadDto?> GetIndividualEvaluationAsync(int debateId, string userId);
}
