namespace DebateLeague.Domain.Enums;

/// <summary>
/// Lifecycle of a debate. Stored as an integer, so NEVER reorder or renumber values;
/// only append new ones (decision D4 in docs/ROADMAP.md).
///
/// Upcoming → Active → AwaitingEvaluation → Evaluating → Evaluated
///                   ↘ Closed (expired with no arguments)
/// A failed evaluation moves Evaluating back to AwaitingEvaluation for a retry.
/// </summary>
public enum DebateStatus
{
    Upcoming = 0,
    Active = 1,
    Closed = 2,
    Evaluated = 3,

    /// <summary>All arguments are in (or the end date passed); queued for evaluation.</summary>
    AwaitingEvaluation = 4,

    /// <summary>The evaluation worker has claimed the debate and is scoring it.</summary>
    Evaluating = 5
}