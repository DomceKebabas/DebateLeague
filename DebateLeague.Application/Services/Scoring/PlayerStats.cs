using DebateLeague.Domain.Entities;
using DebateLeague.Domain.Enums;

namespace DebateLeague.Application.Services.Scoring;

/// <summary>
/// The ONE place that turns an evaluated debate into leaderboard counters (decision D5).
/// Used by the evaluation (once per debate) and by the recompute command, so they always agree.
/// </summary>
public static class PlayerStats
{
    /// <summary>
    /// Records the debate for every member of both teams. Each member earns their own
    /// individual evaluation total (0 if they never argued); W/L follows their team's result.
    /// Requires each member's Team and User to be loaded.
    /// </summary>
    public static void ApplyDebateOutcome(
        IEnumerable<TeamMember> members,
        IReadOnlyDictionary<string, int> pointsByUserId,
        int proScore,
        int conScore)
    {
        foreach (var member in members)
        {
            var points = pointsByUserId.TryGetValue(member.UserId, out var p) ? p : 0;
            member.User.RecordDebate(points, OutcomeFor(member.Team.IsPro, proScore, conScore));
        }
    }

    public static DebateOutcome OutcomeFor(bool isPro, int proScore, int conScore)
    {
        if (proScore == conScore) return DebateOutcome.Tie;
        var proWon = proScore > conScore;
        return isPro == proWon ? DebateOutcome.Win : DebateOutcome.Loss;
    }
}
