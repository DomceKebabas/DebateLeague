using DebateLeague.Domain.Enums;

namespace DebateLeague.Domain.Entities;

public class User
{
    public string Id { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;

    // Leaderboard counters (decision D5). Changed only through RecordDebate / ResetStats,
    // which are called exactly once per evaluated debate (or by the recompute command).
    public int TotalScore { get; private set; }
    public int Wins { get; private set; } = 0;
    public int Losses { get; private set; } = 0;
    public int TotalDebates { get; private set; } = 0;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Records one evaluated debate this user took part in.</summary>
    public void RecordDebate(int pointsEarned, DebateOutcome outcome)
    {
        TotalScore += pointsEarned;
        TotalDebates += 1;
        if (outcome == DebateOutcome.Win) Wins += 1;
        else if (outcome == DebateOutcome.Loss) Losses += 1;
    }

    /// <summary>Clears all counters (used before recomputing them from stored evaluations).</summary>
    public void ResetStats()
    {
        TotalScore = 0;
        Wins = 0;
        Losses = 0;
        TotalDebates = 0;
    }
}