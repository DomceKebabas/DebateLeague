using DebateLeague.Application.DTOs.Leaderboard;

namespace DebateLeague.Application.Interfaces;

public interface ILeaderboardService
{
    Task<List<LeaderboardEntryDto>> GetGlobalLeaderboardAsync(int top = 100);
    Task<List<LeaderboardEntryDto>> GetGroupLeaderboardAsync(int groupId, int top = 100);
    Task<UserStatsDto?> GetUserStatsAsync(string userId, int? groupId = null);
    Task<int> GetUserRankAsync(string userId, int? groupId = null);
    Task UpdateUserStatsAfterDebateAsync(int debateId);
}