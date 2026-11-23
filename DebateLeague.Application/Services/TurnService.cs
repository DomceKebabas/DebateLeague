using DebateLeague.Application.DTOs.Turn;
using DebateLeague.Application.Interfaces;
using DebateLeague.Domain.Entities;
using DebateLeague.Domain.Enums;
using DebateLeague.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace DebateLeague.Application.Services;

/// <summary>
/// The turn engine. Teams alternate (PRO starts); inside a team, members go in TurnOrder.
/// A turn ends when its holder argues (or completes it), or when it is skipped.
/// A skipped member goes to the back of their team's line and gets one more chance; a second
/// skip (or a second expiry) forfeits their turn. When nobody is eligible any more, the
/// sequence is over and the debate is queued for evaluation (or closed if nobody argued).
/// </summary>
public class TurnService : ITurnService
{
    private readonly IAppDbContext _context;
    private readonly ICurrentUser _currentUser;
    private readonly IEvaluationQueue _evaluationQueue;
    private readonly TimeProvider _time;

    private const int LEADER_TIMEOUT_HOURS = 2;
    private const int MEMBER_TIMEOUT_HOURS = 3;

    /// <summary>A member who is skipped this many times forfeits their turn.</summary>
    public const int MaxSkipsPerMember = 2;

    public TurnService(
        IAppDbContext context,
        ICurrentUser currentUser,
        IEvaluationQueue evaluationQueue,
        TimeProvider time)
    {
        _context = context;
        _currentUser = currentUser;
        _evaluationQueue = evaluationQueue;
        _time = time;
    }

    private DateTime Now => _time.GetUtcNow().UtcDateTime;

    public async Task<TurnReadDto?> InitializeFirstTurnAsync(int debateId)
    {
        await GroupAccess.EnsureDebateMemberAsync(_context, debateId, _currentUser.UserId);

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
            throw new DomainException("There can only be 2 teams");

        var proTeam = teams.First(t => t.IsPro);
        var firstMember = proTeam.Members.FirstOrDefault(m => m.IsLeader);

        if (firstMember == null)
            throw new DomainException("Pro team must have a leader to start the debate");

        var now = Now;
        var firstTurn = new Turn
        {
            DebateRoundId = debateId,
            TeamMemberId = firstMember.Id,
            TurnNumber = 1,
            TurnStartedAt = now,
            TurnExpiresAt = now.AddHours(LEADER_TIMEOUT_HOURS)
        };

        _context.Turns.Add(firstTurn);
        await _context.SaveChangesAsync();

        return MapToDto(firstTurn, firstMember);
    }

    public async Task<TurnReadDto?> GetCurrentTurnAsync(int debateId)
    {
        await GroupAccess.EnsureDebateMemberAsync(_context, debateId, _currentUser.UserId);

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
        await GroupAccess.EnsureDebateMemberAsync(_context, debateId, _currentUser.UserId);

        var turns =  await _context.Turns
            .Include(t => t.TeamMember)
            .ThenInclude(m => m.User)
            .Include(t => t.TeamMember.Team)
            .Where(t => t.DebateRoundId == debateId)
            .OrderBy(t => t.TurnNumber)
            .ToListAsync();

        return turns.Select(t => MapToDto(t, t.TeamMember)).ToList();
    }

    /// <summary>Completes the turn. Only its holder or the group owner may do this.</summary>
    public async Task<bool> CompleteTurnAsync(int turnId)
    {
        var turn = await LoadTurnForActionAsync(turnId);

        if (turn == null || turn.IsCompleted || turn.IsSkipped || turn.DebateRound.Status != DebateStatus.Active)
            return false;

        EnsureCanAct(turn);

        turn.IsCompleted = true;
        turn.CompletedAt = Now;
        await _context.SaveChangesAsync();

        await AdvanceToNextTurnAsync(turn.DebateRoundId);

        return true;
    }

    /// <summary>Skips the turn. Only its holder or the group owner may do this.</summary>
    public async Task<bool> SkipTurnAsync(int turnId)
    {
        var turn = await LoadTurnForActionAsync(turnId);

        if (turn == null || turn.IsCompleted || turn.IsSkipped || turn.DebateRound.Status != DebateStatus.Active)
            return false;

        EnsureCanAct(turn);

        await SkipAsync(turn);
        return true;
    }

    /// <summary>
    /// Skips every current turn whose time ran out (called by the background worker, so there
    /// is deliberately no caller check). Returns how many turns were skipped.
    /// </summary>
    public async Task<int> SkipExpiredTurnsAsync(CancellationToken ct = default)
    {
        var now = Now;
        var expiredIds = await _context.Turns
            .Where(t => !t.IsCompleted && !t.IsSkipped
                        && t.TurnExpiresAt <= now
                        && t.DebateRound.Status == DebateStatus.Active)
            .Select(t => t.Id)
            .ToListAsync(ct);

        var skipped = 0;
        foreach (var id in expiredIds)
        {
            var turn = await LoadTurnForActionAsync(id);
            if (turn == null || turn.IsCompleted || turn.IsSkipped) continue;

            await SkipAsync(turn);
            skipped++;
        }

        return skipped;
    }

    private async Task SkipAsync(Turn turn)
    {
        var skipsBefore = await _context.Turns
            .CountAsync(t => t.DebateRoundId == turn.DebateRoundId
                             && t.TeamMemberId == turn.TeamMemberId
                             && t.IsSkipped);

        turn.IsSkipped = true;
        turn.CompletedAt = Now;

        // First skip: back of the line (they still get another chance). Later skips forfeit.
        if (skipsBefore + 1 < MaxSkipsPerMember)
        {
            var maxOrder = await _context.TeamMembers
                .Where(m => m.TeamId == turn.TeamMember.TeamId)
                .MaxAsync(m => m.TurnOrder);
            turn.TeamMember.TurnOrder = maxOrder + 1;
        }

        await _context.SaveChangesAsync();
        await AdvanceToNextTurnAsync(turn.DebateRoundId);
    }

    public async Task<TurnReadDto?> AdvanceToNextTurnAsync(int debateId)
    {
        var lastTurn = await _context.Turns
            .Include(t => t.TeamMember)
            .ThenInclude(m => m.User)
            .Include(t => t.TeamMember.Team)
            .Where(t => t.DebateRoundId == debateId)
            .OrderByDescending(t => t.TurnNumber)
            .FirstOrDefaultAsync();

        if (lastTurn == null)
            return null;

        // Who is finished: members who completed a turn, or were skipped too often.
        var finishedTurns = await _context.Turns
            .Where(t => t.DebateRoundId == debateId && (t.IsCompleted || t.IsSkipped))
            .Select(t => new { t.TeamMemberId, t.IsCompleted })
            .ToListAsync();

        var completedIds = finishedTurns.Where(t => t.IsCompleted).Select(t => t.TeamMemberId).ToHashSet();
        var skipCounts = finishedTurns.Where(t => !t.IsCompleted)
            .GroupBy(t => t.TeamMemberId)
            .ToDictionary(g => g.Key, g => g.Count());

        bool IsEligible(TeamMember m) =>
            !completedIds.Contains(m.Id) && skipCounts.GetValueOrDefault(m.Id) < MaxSkipsPerMember;

        var teams = await _context.Teams
            .Include(t => t.Members.OrderBy(m => m.TurnOrder))
            .ThenInclude(m => m.User)
            .Where(t => t.DebateRoundId == debateId)
            .ToListAsync();

        // The other team goes next; if it has nobody left, the same team carries on.
        var currentTeamIsPro = lastTurn.TeamMember.Team.IsPro;
        var nextMember = teams
            .OrderBy(t => t.IsPro == currentTeamIsPro ? 1 : 0)
            .SelectMany(t => t.Members.OrderBy(m => m.TurnOrder))
            .FirstOrDefault(IsEligible);

        if (nextMember == null)
        {
            await FinishSequenceAsync(debateId);
            return null;
        }

        var timeoutHours = nextMember.IsLeader ? LEADER_TIMEOUT_HOURS : MEMBER_TIMEOUT_HOURS;
        var now = Now;
        var newTurn = new Turn
        {
            DebateRoundId = debateId,
            TeamMemberId = nextMember.Id,
            TurnNumber = lastTurn.TurnNumber + 1,
            TurnStartedAt = now,
            TurnExpiresAt = now.AddHours(timeoutHours)
        };

        _context.Turns.Add(newTurn);
        await _context.SaveChangesAsync();

        return MapToDto(newTurn, nextMember);
    }

    /// <summary>
    /// Nobody has a turn left: the debate goes to the evaluation worker, or closes if nobody argued.
    /// </summary>
    private async Task FinishSequenceAsync(int debateId)
    {
        var debate = await _context.DebateRounds.FindAsync(debateId);
        if (debate == null || debate.Status != DebateStatus.Active)
            return;

        var anyArguments = await _context.Arguments
            .AnyAsync(a => a.DebateRoundId == debateId && !a.IsAI);

        if (anyArguments)
        {
            debate.MarkAwaitingEvaluation();
            await _context.SaveChangesAsync();
            _evaluationQueue.Enqueue(debateId);
        }
        else
        {
            debate.Close();
            await _context.SaveChangesAsync();
        }
    }

    public async Task<bool> IsUsersTurnAsync(int debateId, string userId)
    {
        var currentTurn = await _context.Turns
            .Include(t => t.TeamMember)
            .Where(t => t.DebateRoundId == debateId && !t.IsCompleted && !t.IsSkipped)
            .OrderByDescending(t => t.TurnNumber)
            .FirstOrDefaultAsync();

        if (currentTurn == null)
            return false;

        // An expired turn no longer counts, even before the worker gets around to skipping it.
        if (currentTurn.TurnExpiresAt <= Now)
            return false;

        return currentTurn.TeamMember.UserId == userId;
    }

    private Task<Turn?> LoadTurnForActionAsync(int turnId) =>
        _context.Turns
            .Include(t => t.TeamMember)
            .ThenInclude(m => m.Team)
            .Include(t => t.DebateRound)
            .ThenInclude(d => d.Group)
            .FirstOrDefaultAsync(t => t.Id == turnId);

    private void EnsureCanAct(Turn turn)
    {
        var userId = _currentUser.UserId;
        var isHolder = userId != null && turn.TeamMember.UserId == userId;
        var isGroupOwner = userId != null && turn.DebateRound.Group.OwnerId == userId;

        if (!isHolder && !isGroupOwner)
            throw new ForbiddenException("Only the player whose turn it is, or the group owner, can do this.");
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
