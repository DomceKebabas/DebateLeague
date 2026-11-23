namespace DebateLeague.Application.Interfaces;

/// <summary>
/// Wakes the evaluation worker so a newly queued debate is evaluated immediately instead of
/// at the next poll. This is only a signal: the durable queue is the database itself (debates
/// with Status = AwaitingEvaluation), so a lost signal never loses work.
/// </summary>
public interface IEvaluationQueue
{
    void Enqueue(int debateId);
}
