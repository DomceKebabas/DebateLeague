
using DebateLeague.Application.DTOs.AIResult;
using DebateLeague.Application.DTOs.Argument;
using DebateLeague.Application.DTOs.DebateRound;
using DebateLeague.Application.DTOs.Vote;
using DebateLeague.Application.Interfaces;
using DebateLeague.Domain.Entities;
using DebateLeague.Domain.Exceptions;
using DebateLeague.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DebateLeague.Application.Services;

public class DebateService : IDebateService
{
    private readonly IAppDbContext _context;
    private readonly TimeProvider _time;
    private readonly ICurrentUser _currentUser;
    private readonly ILogger<DebateService> _logger;

    public DebateService(IAppDbContext context, TimeProvider time, ICurrentUser currentUser, ILogger<DebateService> logger)
    {
        _logger = logger;
        _context = context;
        _time = time;
        _currentUser = currentUser;
    }

    /// <summary>Dates are stored in UTC. A date with no kind (as JSON without "Z" gives) is taken as UTC.</summary>
    private static DateTime ToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };

    public async Task<int> ActivateStartedDebatesAsync(CancellationToken ct = default)
    {
        var now = _time.GetUtcNow().UtcDateTime;
        var due = await _context.DebateRounds
            .Where(d => d.Status == DebateStatus.Upcoming && d.StartDate <= now)
            .ToListAsync(ct);

        foreach (var debate in due)
            debate.Activate();

        if (due.Count > 0)
            await _context.SaveChangesAsync(ct);
        return due.Count;
    }

    public async Task<List<DebateRoundReadDto>> GetActiveDebatesAsync(int? groupId = null)
    {
        // "Active" for the debate room: in progress, being evaluated, or finished with results.
        // The frontend keeps showing a debate through evaluation until its results arrive.
        var visible = new[]
        {
            DebateStatus.Active, DebateStatus.AwaitingEvaluation, DebateStatus.Evaluating, DebateStatus.Evaluated
        };
        var userId = _currentUser.UserId;
        var query = _context.DebateRounds
            .Include(d => d.Group)
            .Where(d => visible.Contains(d.Status));

        if (groupId.HasValue)
        {
            await GroupAccess.EnsureGroupMemberAsync(_context, groupId.Value, userId);
            query = query.Where(d => d.GroupId == groupId.Value);
        }
        else
        {
            // Without a group filter: the debates of the groups the caller belongs to.
            query = query.Where(d => d.Group.GroupMembers.Any(m => m.UserId == userId));
        }

        var debates = await query
            .OrderByDescending(d => d.StartDate)
            .ToListAsync();

        return debates.Select(d => new DebateRoundReadDto
        {
            Id = d.Id,
            Topic = d.Topic,
            StartDate = d.StartDate,
            EndDate = d.EndDate,
            Status = d.Status,
            GroupName = d.Group.Name,
            GroupId = d.GroupId
        }).ToList();
    }

    public async Task<DebateRoundReadDto?> GetDebateByIdAsync(int id)
    {
        var debate = await _context.DebateRounds
            .Include(d => d.Group)
            .FirstOrDefaultAsync(d => d.Id == id);

        if (debate == null)
            return null;

        await GroupAccess.EnsureGroupMemberAsync(_context, debate.GroupId, _currentUser.UserId);

        return new DebateRoundReadDto
        {
            Id = debate.Id,
            Topic = debate.Topic,
            StartDate = debate.StartDate,
            EndDate = debate.EndDate,
            Status = debate.Status,
            GroupName = debate.Group.Name,
            GroupId = debate.GroupId
        };
    }

    public async Task<DebateRoundReadDto?> CreateDebateAsync(DebateRoundCreateDto dto)
    {
        var groupId = dto.GroupId;

        var group = await _context.Groups.FindAsync(groupId);
        if (group == null)
            return null;

        // Only the group's owner starts debates.
        if (group.OwnerId != _currentUser.UserId)
            throw new ForbiddenException("Only the group owner can create debates.");

        var startDate = ToUtc(dto.StartDate);
        var endDate = ToUtc(dto.EndDate);

        // Validate date range
        if (endDate <= startDate)
            return null; // Invalid: end date must be after start date

        // The initial status (Upcoming / Active / Closed) follows from the dates.
        var debate = DebateRound.Create(dto.Topic, startDate, endDate, groupId, _time.GetUtcNow().UtcDateTime);

        _context.DebateRounds.Add(debate);
        await _context.SaveChangesAsync();

        return new DebateRoundReadDto
        {
            Id = debate.Id,
            Topic = debate.Topic,
            StartDate = debate.StartDate,
            EndDate = debate.EndDate,
            Status = debate.Status,
            GroupName = group.Name,
            GroupId = debate.GroupId
        };
    }

    public async Task<DebateRoundReadDto?> UpdateDebateAsync(int id, DebateRoundUpdateDto dto, string? userId = null)
    {
        var debate = await _context.DebateRounds
            .Include(d => d.Group)
            .FirstOrDefaultAsync(d => d.Id == id);

        if (debate == null)
            return null;

        // Authorization: Only the group owner can update the debate
        if (userId != null && debate.Group.OwnerId != userId)
            return null;

        // dto.Status is ignored: the status follows from the dates and the game flow, never from a client.
        debate.Reschedule(dto.Topic, ToUtc(dto.StartDate), ToUtc(dto.EndDate));

        await _context.SaveChangesAsync();

        return new DebateRoundReadDto
        {
            Id = debate.Id,
            Topic = debate.Topic,
            StartDate = debate.StartDate,
            EndDate = debate.EndDate,
            Status = debate.Status,
            GroupName = debate.Group.Name,
            GroupId = debate.GroupId
        };
    }

    public async Task<bool> DeleteDebateAsync(int id, string? userId = null)
    {
        var debate = await _context.DebateRounds
            .Include(d => d.Group)
            .FirstOrDefaultAsync(d => d.Id == id);

        if (debate == null)
            return false;

        // Authorization: Only the group owner can delete the debate
        if (userId != null && debate.Group.OwnerId != userId)
            return false;

        _context.DebateRounds.Remove(debate);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> VoteOnDebateAsync(int debateId, string userId, bool isPro)
    {
        var debate = await _context.DebateRounds
            .Include(d => d.Group)
            .ThenInclude(g => g.GroupMembers)
            .FirstOrDefaultAsync(d => d.Id == debateId);
    
        if (debate == null || debate.Status != DebateStatus.Active)
        {
            _logger.LogInformation("Vote rejected: debate {DebateId} not found or not active", debateId);
            return false;
        }

        // Check if user is a member of the group
        var isMember = debate.Group.GroupMembers.Any(gm => gm.UserId == userId);
        if (!isMember)
        {
            _logger.LogInformation("Vote rejected: user {UserId} is not a member of group {GroupId}", userId, debate.GroupId);
            return false;
        }

        // PATAISYTA: Check if user already voted FOR THIS SPECIFIC DEBATE
        var existingVote = await _context.Votes
            .FirstOrDefaultAsync(v => v.DebateRoundId == debateId && v.UserId == userId);

        if (existingVote != null)
        {
            _logger.LogInformation("Vote rejected: user {UserId} already voted in debate {DebateId}", userId, debateId);
            return false;
        }

        // Create a vote
        var vote = new Vote
        {
            DebateRoundId = debateId,
            UserId = userId,
            IsPro = isPro,
            VotedAt = DateTime.UtcNow
        };

        _context.Votes.Add(vote);
        await _context.SaveChangesAsync();
    
        _logger.LogInformation("Vote recorded: user {UserId} voted {Side} in debate {DebateId}", userId, isPro ? "PRO" : "CON", debateId);
    
        return true;
    }

    public async Task<List<ArgumentReadDto>> GetDebateArgumentsAsync(int debateId)
    {
        await GroupAccess.EnsureDebateMemberAsync(_context, debateId, _currentUser.UserId);
        var arguments = await _context.Arguments
            .Include(a => a.User)
            .Where(a => a.DebateRoundId == debateId)
            .OrderBy(a => a.CreatedAt)
            .ToListAsync();

        return arguments.Select(a => new ArgumentReadDto
        {
            Id = a.Id,
            DebateRoundId = a.DebateRoundId,
            Content = a.Content,
            IsPro = a.IsPro,
            IsAI = a.IsAI,
            CreatedAt = a.CreatedAt,
            UserId = a.UserId,
            Username = a.User?.Username
        }).ToList();
    }

    public async Task<AIResultReadDto?> GetDebateResultAsync(int debateId)
    {
        await GroupAccess.EnsureDebateMemberAsync(_context, debateId, _currentUser.UserId);
        var result = await _context.AIResults
            .FirstOrDefaultAsync(r => r.DebateRoundId == debateId);

        if (result == null)
            return null;

        return new AIResultReadDto
        {
            Id = result.Id,
            DebateRoundId = result.DebateRoundId,
            Summary = result.Summary,
            ProScore = result.ProScore,
            ConScore = result.ConScore,
            CreatedAt = result.CreatedAt
        };
    }

    public async Task<List<VoteReadDto>> GetDebateVotesAsync(int debateId)
    {
        await GroupAccess.EnsureDebateMemberAsync(_context, debateId, _currentUser.UserId);

        // Project to a DTO: returning Vote entities serialized User.PasswordHash and Email.
        return await _context.Votes
            .Where(v => v.DebateRoundId == debateId)
            .OrderBy(v => v.VotedAt)
            .Select(v => new VoteReadDto
            {
                Id = v.Id,
                DebateRoundId = v.DebateRoundId,
                UserId = v.UserId,
                Username = v.User.Username,
                IsPro = v.IsPro,
                VotedAt = v.VotedAt
            })
            .ToListAsync();
    }
}