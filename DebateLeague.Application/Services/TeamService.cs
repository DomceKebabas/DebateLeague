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
    private static readonly Random _random = new Random();

    public TeamService(DebateDbContext context)
    {
        _context = context;
    }
    
    public async Task<List<TeamReadDto>> CreateTeamsFromVotesAsync(int debateId)
    {
        try
        {
            // Check if teams already exist
            var existingTeams = await _context.Teams
                .Where(t => t.DebateRoundId == debateId)
                .ToListAsync();

            if (existingTeams.Any())
                return await GetDebateTeamsAsync(debateId);

            // Validate team creation requirements
            var (canCreate, message) = await CanCreateTeamsAsync(debateId);
            if (!canCreate)
                throw new InvalidOperationException(message);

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
            await _context.SaveChangesAsync();

            // Create CON team
            var conTeam = new Team
            {
                DebateRoundId = debateId,
                IsPro = false,
                WordLimit = TEAM_WORD_LIMIT
            };
            _context.Teams.Add(conTeam);
            await _context.SaveChangesAsync();

            // Add PRO members
            await AddTeamMembersAsync(proTeam.Id, proVoters);

            // Add CON members
            await AddTeamMembersAsync(conTeam.Id, conVoters);

            await _context.SaveChangesAsync();

            return await GetDebateTeamsAsync(debateId);
        }
        catch (DbUpdateException ex)
        {
            // Handle race condition: teams were created by another request
            // The unique constraint (DebateRoundId, IsPro) will cause this exception
            Console.WriteLine($"Team creation race condition detected for debate {debateId}: {ex.Message}");

            // Return existing teams
            var existingTeams = await _context.Teams
                .Where(t => t.DebateRoundId == debateId)
                .ToListAsync();

            if (existingTeams.Any())
                return await GetDebateTeamsAsync(debateId);

            // If still no teams, something else went wrong
            throw new InvalidOperationException("Failed to create teams due to a database error", ex);
        }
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
            .Include(m => m.Team)
            .ThenInclude(t => t.Members)
            .FirstOrDefaultAsync(m => m.TeamId == teamId && m.UserId == userId && m.IsLeader);
    
        if (currentLeader == null)
        {
            Console.WriteLine($"User {userId} is not the leader of team {teamId}");
            return false;
        }
    
        // Check if this is the only member
        var teamMemberCount = currentLeader.Team.Members.Count;
        if (teamMemberCount == 1)
        {
            Console.WriteLine($"Cannot decline - only 1 member in team {teamId}");
            throw new InvalidOperationException("Cannot decline leadership when you are the only team member");
        }
    
        // Find next leader by turn order
        var nextLeader = await _context.TeamMembers
            .Where(m => m.TeamId == teamId && m.Id != currentLeader.Id)
            .OrderBy(m => m.TurnOrder)
            .FirstOrDefaultAsync();
    
        if (nextLeader == null)
        {
            Console.WriteLine($"No next leader found for team {teamId}");
            return false;
        }
    
        // Transfer leadership
        currentLeader.IsLeader = false;
        nextLeader.IsLeader = true;
    
        await _context.SaveChangesAsync();
    
        Console.WriteLine($"Leadership transferred from {currentLeader.UserId} to {nextLeader.UserId} in team {teamId}");
    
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

        // Use static Random instance to avoid sequence repetition issues
        List<Vote> shuffledVoters;
        lock (_random)
        {
            shuffledVoters = voters.OrderBy(x => _random.Next()).ToList();
        }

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
    
    public async Task<(bool CanCreate, string Message)> CanCreateTeamsAsync(int debateId)
    {
        var debate = await _context.DebateRounds
            .Include(d => d.Group)
            .ThenInclude(g => g.GroupMembers)
            .FirstOrDefaultAsync(d => d.Id == debateId);
    
        if (debate == null)
            return (false, "Debate not found");
    
        var totalMembers = debate.Group.GroupMembers.Count;
        var votes = await _context.Votes
            .Where(v => v.DebateRoundId == debateId)
            .ToListAsync();
    
        var voteCount = votes.Count;
        var proCount = votes.Count(v => v.IsPro);
        var conCount = votes.Count(v => !v.IsPro);
    
        // Minimum 50% participation
        var required = (int)Math.Ceiling(totalMembers / 2.0);
        if (voteCount < required)
            return (false, $"Need at least {required} votes (currently {voteCount}/{totalMembers})");
    
        // Each team needs at least 1 member
        if (proCount == 0)
            return (false, "PRO team needs at least 1 member");
    
        if (conCount == 0)
            return (false, "CON team needs at least 1 member");
    
        return (true, $"Ready! {voteCount}/{totalMembers} voted - PRO: {proCount}, CON: {conCount}");
    }
}