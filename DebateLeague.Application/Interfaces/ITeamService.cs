using DebateLeague.Application.DTOs.Team;

namespace DebateLeague.Application.Interfaces;

public interface ITeamService
{
    Task<List<TeamReadDto>> CreateTeamsFromVotesAsync(int debateId);
    Task<List<TeamReadDto>> GetDebateTeamsAsync(int debateId);
    Task<TeamReadDto?> GetUserTeamAsync(int debateId, string userId);
    Task<bool> DeclineLeadershipAsync(int teamId, string userId);
    Task<bool> UpdateWordUsageAsync(int teamMemberId, int wordsUsed);
    Task<(bool CanCreate, string Message)> CanCreateTeamsAsync(int debateId);
}