using DebateLeague.Application.Data;
using DebateLeague.Application.DTOs.Turn;
using DebateLeague.Application.Interfaces;
using DebateLeague.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DebateLeague.Application.Services;

public class TurnService : ITurnService
{
    private readonly DebateDbContext _context;
    private const int LEADER_TIMEOUT_HOURS = 2;
    private const int MEMBER_TIMEOUT_HOURS = 3;

    public TurnService(DebateDbContext context)
    {
        _context = context;
    }

    public async Task<TurnReadDto?> InitializeFirstTurnAsync(int debateId)
    {
        var existingTurn = await _context.Turns
            .FirstOrDefaultAsync(m => m.DebateRoundId == debateId);
        
        if (existingTurn != null)
            return await GetCurrentTurnAsync(debateId);
        
        var teams = await _context.Teams
            .Include(t => t.Members.OrderBy(m => m.TurnOrder))
            .ThenInclude(m => m.User)
            .Where(t => t.DebateRoundId == debateId)
            .ToListAsync();
        
        if (teams.Count != 2)
            throw new InvalidOperationException("There can only be 2 teams");
        
        var proTeam = teams.First(t => t.IsPro);
        var firstMember = proTeam.Members.FirstOrDefault(m => m.IsLeader);

        if (firstMember == null)
            throw new InvalidOperationException("Pro team must have a leader to start the debate");

        var firstTurn = new Turn
        {
            DebateRoundId = debateId,
            TeamMemberId = firstMember.Id,
            TurnNumber = 1,
            TurnStartedAt = DateTime.UtcNow,
            TurnExpiresAt = DateTime.UtcNow.AddHours(LEADER_TIMEOUT_HOURS)
        };
        
        _context.Turns.Add(firstTurn);
        await _context.SaveChangesAsync();

        Console.WriteLine($"🎯 Turn initialized for debate {debateId}: User {firstMember.UserId} (Turn #{firstTurn.TurnNumber})");

        return MapToDto(firstTurn, firstMember);
    }

    public async Task<TurnReadDto?> GetCurrentTurnAsync(int debateId)
    {
        var turn = await _context.Turns
            .Include(t => t.TeamMember)
            .ThenInclude(m => m.User)
            .Include(t => t.TeamMember.Team)
            .Where(t => t.DebateRoundId == debateId && !t.IsCompleted && !t.IsSkipped)
            .OrderByDescending(t => t.TurnNumber)
            .FirstOrDefaultAsync();

        if (turn == null)
            return null;

        return MapToDto(turn, turn.TeamMember);
    }

    public async Task<List<TurnReadDto>> GetTurnHistoryAsync(int debateId)
    {
        var turns =  await _context.Turns
            .Include(t => t.TeamMember)
            .ThenInclude(m => m.User)
            .Include(t => t.TeamMember.Team)
            .Where(t => t.DebateRoundId == debateId)
            .OrderBy(t => t.TurnNumber)
            .ToListAsync();

        return turns.Select(t => MapToDto(t, t.TeamMember)).ToList();
    }

    public async Task<bool> CompleteTurnAsync(int turnId)
    {
        var turn = await _context.Turns
            .Include(t => t.TeamMember)
            .FirstOrDefaultAsync(t => t.Id == turnId);
        
        if (turn == null || turn.IsCompleted)
            return false;
        
        turn.IsCompleted = true;
        turn.CompletedAt = DateTime.UtcNow;
        
        await _context.SaveChangesAsync();

        Console.WriteLine($"✅ Turn {turnId} completed for user {turn.TeamMember.UserId}");

        await AdvanceToNextTurnAsync(turn.DebateRoundId);

        return true;
    }

    public async Task<bool> SkipTurnAsync(int turnId)
    {
        var turn = await _context.Turns.FindAsync(turnId);

        if (turn == null)
            return false;

        turn.IsSkipped = true;
        turn.CompletedAt = DateTime.UtcNow;
        
        await _context.SaveChangesAsync();
        
        var member = await _context.TeamMembers.FindAsync(turn.TeamMemberId);
        if (member != null)
        {
            var maxOrder = await _context.TeamMembers
                .Where(m => m.TeamId == member.TeamId)
                .MaxAsync(m => m.TurnOrder);
            
            member.TurnOrder = maxOrder + 1;
            await _context.SaveChangesAsync();
        }
        
        await AdvanceToNextTurnAsync(turn.DebateRoundId);
        
        return true;
    }

    public async Task<TurnReadDto?> AdvanceToNextTurnAsync(int debateId)
    {
        var lastTurn = await _context.Turns
            .Include(t => t.TeamMember)
            .ThenInclude(m => m.User)
            .Where(t => t.DebateRoundId == debateId)
            .OrderByDescending(t => t.TurnNumber)
            .FirstOrDefaultAsync();

        if (lastTurn == null)
            return null;

        // Fetch all completed/skipped turns upfront to avoid N+1 query problem
        var completedTurnMemberIds = await _context.Turns
            .Where(t => t.DebateRoundId == debateId && (t.IsCompleted || t.IsSkipped))
            .Select(t => t.TeamMemberId)
            .ToListAsync();

        var currentTeamIsPro = lastTurn.TeamMember.Team.IsPro;
        var nextTeam = await _context.Teams
            .Include(t => t.Members.OrderBy(m => m.TurnOrder))
            .ThenInclude(m => m.User)
            .Where(t => t.DebateRoundId == debateId && t.IsPro != currentTeamIsPro)
            .FirstOrDefaultAsync();

        if (nextTeam == null)
            return null;

        var nextMember = nextTeam.Members
            .FirstOrDefault(m => !completedTurnMemberIds.Contains(m.Id));

        if (nextMember == null)
        {
            // All members from this team have responded, go back to first team
            var otherTeam = await _context.Teams
                .Include(t => t.Members.OrderBy(m => m.TurnOrder))
                .ThenInclude(m => m.User)
                .Where(t => t.DebateRoundId == debateId && t.IsPro == currentTeamIsPro)
                .FirstOrDefaultAsync();

            nextMember = otherTeam?.Members
                .FirstOrDefault(m => !completedTurnMemberIds.Contains(m.Id));

            if (nextMember == null)
            {
                Console.WriteLine($"🏁 All turns completed for debate {debateId}");
                return null; // All members have responded - debate complete
            }
        }
        
        var timeoutHours = nextMember.IsLeader ? LEADER_TIMEOUT_HOURS : MEMBER_TIMEOUT_HOURS;
        
        var newTurn = new Turn
        {
            DebateRoundId = debateId,
            TeamMemberId = nextMember.Id,
            TurnNumber = lastTurn.TurnNumber + 1,
            TurnStartedAt = DateTime.UtcNow,
            TurnExpiresAt = DateTime.UtcNow.AddHours(timeoutHours)
        };

        _context.Turns.Add(newTurn);
        await _context.SaveChangesAsync();

        Console.WriteLine($"🎯 Advanced to turn {newTurn.TurnNumber} for user {nextMember.UserId}");

        return MapToDto(newTurn, nextMember);
    }

    public async Task<bool> IsUsersTurnAsync(int debateId, string userId)
    {
        var currentTurn = await _context.Turns
            .Include(t => t.TeamMember)
            .Where(t => t.DebateRoundId == debateId && !t.IsCompleted && !t.IsSkipped)
            .OrderByDescending(t => t.TurnNumber)
            .FirstOrDefaultAsync();
        
        if (currentTurn == null)
        {
            Console.WriteLine($"⚠️ No active turn found for debate {debateId}");
            return false;
        }
        
        var isUsersTurn = currentTurn.TeamMember.UserId == userId;
        Console.WriteLine($"🔍 Debate {debateId}: Is {userId}'s turn? {isUsersTurn} (Current turn user: {currentTurn.TeamMember.UserId})");
        
        return isUsersTurn;
    }

    private TurnReadDto MapToDto(Turn turn, TeamMember member)
    {
        return new TurnReadDto
        {
            Id = turn.Id,
            DebateRoundId = turn.DebateRoundId,
            TeamMemberId = turn.TeamMemberId,
            UserId = member.UserId,
            Username = member.User.Username,
            IsPro = member.Team.IsPro,
            IsLeaderTurn = member.IsLeader,
            TurnNumber = turn.TurnNumber,
            TurnStartedAt = turn.TurnStartedAt,
            TurnExpiresAt = turn.TurnExpiresAt,
            IsCompleted = turn.IsCompleted,
            IsSkipped = turn.IsSkipped
        };
    }
}