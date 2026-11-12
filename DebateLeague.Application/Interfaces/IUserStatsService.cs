namespace DebateLeague.Application.Interfaces;

public record StatsRecomputeSummary(int UsersReset, int DebatesApplied);

public interface IUserStatsService
{
    /// <summary>
    /// Rebuilds every user's TotalScore / Wins / Losses / TotalDebates from the stored
    /// evaluations, using the same math as the live evaluation (PlayerStats). Repairs counters
    /// that were double-counted before Phase 2. Run with: dotnet run -- recompute-stats
    /// </summary>
    Task<StatsRecomputeSummary> RecomputeAllAsync(CancellationToken ct = default);
}
