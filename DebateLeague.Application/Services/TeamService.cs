using DebateLeague.Application.Data;
using DebateLeague.Application.DTOs.Team;
using DebateLeague.Application.Interfaces;
using DebateLeague.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DebateLeague.Application.Services;

public class TeamService : ITeamService
{
    private readonly DebateDbContext _context;
    private const int TEAM_WORD_LIMIT = 1000;
    private const int DEFAULT_WORDS_PER_MEMBER = 300;

    public TeamService(DebateDbContext context)
    {
        _context = context;
    }
    
    public async Task<List<TeamReadDto>> CreateTeamsFromVotesAsync(int debateId)
    {
        var existingTeams = await _context.Teams
            .Include(t => t.DebateRoundId == debateId)
            .ToListAsync();

        if (existingTeams.Any())
            return await GetDebateTeamsAsync(debateId); //TODO GetDebateTeamsAsync
        
        var votes = await _context.Votes
            .Include(v => v.User)
            .Where(v => v.DebateRoundId == debateId)
            .ToListAsync();
        
        if (!votes.Any())
            throw new InvalidOperationException("No votes found for this debate");
        
        var ProVoters = votes.Where(v => v.IsPro).ToList();
        var ConVoters = votes.Where(v => !v.IsPro).ToList();
        
        var ProTeam = new Team
        {
            DebateRoundId = debateId,
            IsPro = true,
            WordLimit = TEAM_WORD_LIMIT
        };
        _context.Teams.Add(ProTeam);
        await _context.SaveChangesAsync();

        var ConTeam = new Team
        {
            DebateRoundId = debateId,
            IsPro = false,
            WordLimit = TEAM_WORD_LIMIT
        };
        _context.Teams.Add(ConTeam);
        await _context.SaveChangesAsync();
        
        await AddTeamMembersAsync(ProTeam.Id, ProVoters); //AddTeamMembersAsync
        await AddTeamMembersAsync(ConTeam.Id, ConVoters);
        _context.SaveChanges();
        
        return await GetDebateTeamsAsync(debateId);
    }
}