using DebateLeague.Application.DTOs.Team;

namespace DebateLeague.Application.Interfaces;

public interface ITeamService
{
    Task<List<TeamReadDto>> CreateTeamsFromVotesAsync(int debateId);
}