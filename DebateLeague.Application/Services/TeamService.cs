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
        // Check if teams already exist
        var existingTeams = await _context.Teams
            .Where(t => t.DebateRoundId == debateId)
            .ToListAsync();

        if (existingTeams.Any())
            return await GetDebateTeamsAsync(debateId);

        // Get all votes for this debate
        var votes = await _context.Votes
            .Include(v => v.User)
            .Where(v => v.DebateRoundId == debateId)
            .ToListAsync();

        if (!votes.Any())
            throw new InvalidOperationException("No votes found for this debate");

        // Separate PRO and CON voters
        var proVoters = votes.Where(v => v.IsPro).ToList();
        var conVoters = votes.Where(v => !v.IsPro).ToList();

        // Create PRO team
        var proTeam = new Team
        {
            DebateRoundId = debateId,
            IsPro = true,
            WordLimit = TEAM_WORD_LIMIT
        };
        _context.Teams.Add(proTeam);
        await _context.SaveChangesAsync(); // Save to get ID

        // Create CON team
        var conTeam = new Team
        {
            DebateRoundId = debateId,
            IsPro = false,
            WordLimit = TEAM_WORD_LIMIT
        };
        _context.Teams.Add(conTeam);
        await _context.SaveChangesAsync(); // Save to get ID

        // Add PRO members
        await AddTeamMembersAsync(proTeam.Id, proVoters);

        // Add CON members
        await AddTeamMembersAsync(conTeam.Id, conVoters);

        await _context.SaveChangesAsync();

        return await GetDebateTeamsAsync(debateId);
    }

    public async Task<List<TeamReadDto>> GetDebateTeamsAsync(int debateId)
    {
        var teams = await _context.Teams
            .Include(t => t.Members)
            .ThenInclude(m => m.User)
            .Where(t => t.DebateRoundId == debateId)
            .ToListAsync();

        return teams.Select(t => new TeamReadDto
        {
            Id = t.Id,
            DebateRoundId = t.DebateRoundId,
            IsPro = t.IsPro,
            TotalWordsUsed = t.TotalWordsUsed,
            WordLimit = t.WordLimit,
            Members = t.Members.OrderBy(m => m.TurnOrder).Select(m => new TeamMemberReadDto
            {
                Id = m.Id,
                TeamId = m.TeamId,
                UserId = m.UserId,
                Username = m.User.Username,
                IsLeader = m.IsLeader,
                TurnOrder = m.TurnOrder,
                WordsAllocated = m.WordsAllocated,
                WordsUsed = m.WordsUsed
            }).ToList()
        }).ToList();
    }

    public async Task<TeamReadDto?> GetUserTeamAsync(int debateId, string userId)
    {
        var team = await _context.Teams
            .Include(t => t.Members)
            .ThenInclude(m => m.User)
            .Where(t => t.DebateRoundId == debateId)
            .FirstOrDefaultAsync(t => t.Members.Any(m => m.UserId == userId));
        
        if (team == null)
            return null;

        return new TeamReadDto
        {
            Id = team.Id,
            DebateRoundId = team.DebateRoundId,
            IsPro = team.IsPro,
            TotalWordsUsed = team.TotalWordsUsed,
            WordLimit = team.WordLimit,
            Members = team.Members.OrderBy(m => m.TurnOrder).Select(m => new TeamMemberReadDto
            {
                Id = m.Id,
                TeamId = m.TeamId,
                UserId = m.UserId,
                Username = m.User.Username,
                IsLeader = m.IsLeader,
                TurnOrder = m.TurnOrder,
                WordsAllocated = m.WordsAllocated,
                WordsUsed = m.WordsUsed
            }).ToList()
        };
    }

    public async Task<bool> DeclineLeadershipAsync(int teamId, string userId)
    {
        var currentLeader = await _context.TeamMembers
            .FirstOrDefaultAsync(m => m.TeamId == teamId && m.UserId == userId && m.IsLeader);
        
        if (currentLeader == null)
            return false;
        
        var nextLeader = await  _context.TeamMembers
            .Where(m => m.TeamId == teamId && m.Id != currentLeader.Id)
            .OrderBy(m => m.TurnOrder)
            .FirstOrDefaultAsync();
        
        if (nextLeader == null)
            return false;
        
        currentLeader.IsLeader = false;
        nextLeader.IsLeader = true;
        
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> UpdateWordUsageAsync(int teamMemberId, int wordsUsed)
    {
        var member = await _context.TeamMembers
            .Include(m => m.Team)
            .FirstOrDefaultAsync(m => m.Id == teamMemberId);

        if (member == null)
            return false;

        // Check if within personal limit
        if (wordsUsed > member.WordsAllocated)
            return false;

        // Calculate team total
        var teamMembers = await _context.TeamMembers
            .Where(m => m.TeamId == member.TeamId)
            .ToListAsync();

        var teamTotal = teamMembers.Where(m => m.Id != teamMemberId).Sum(m => m.WordsUsed) + wordsUsed;

        // Check if within team limit
        if (teamTotal > member.Team.WordLimit)
            return false;

        member.WordsUsed = wordsUsed;
        member.Team.TotalWordsUsed = teamTotal;

        await _context.SaveChangesAsync();
        return true;
    }

    private async Task AddTeamMembersAsync(int teamId, List<Vote> voters)
    {
        if (!voters.Any()) return;

        var random = new Random();
        var shuffledVoters = voters.OrderBy(x => random.Next()).ToList();

        for (int i = 0; i < shuffledVoters.Count; i++)
        {
            var member = new TeamMember
            {
                TeamId = teamId,
                UserId = shuffledVoters[i].UserId,
                IsLeader = i == 0,
                TurnOrder = i + 1,
                WordsAllocated = DEFAULT_WORDS_PER_MEMBER
            };
            _context.TeamMembers.Add(member);
        }
    }
    
    
    
    
}