
using DebateLeague.Application.DTOs.AIResult;
using DebateLeague.Application.DTOs.Argument;
using DebateLeague.Application.DTOs.DebateRound;
using DebateLeague.Application.DTOs.Vote;
using DebateLeague.Application.Interfaces;
using DebateLeague.Domain.Entities;
using DebateLeague.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace DebateLeague.Application.Services;

public class DebateService : IDebateService
{
    private readonly IAppDbContext _context;
    private readonly TimeProvider _time;

    public DebateService(IAppDbContext context, TimeProvider time)
    {
        _context = context;
        _time = time;
    }

    public async Task<List<DebateRoundReadDto>> GetActiveDebatesAsync(int? groupId = null)
    {
        // "Active" for the debate room: in progress, being evaluated, or finished with results.
        // The frontend keeps showing a debate through evaluation until its results arrive.
        var visible = new[]
        {
            DebateStatus.Active, DebateStatus.AwaitingEvaluation, DebateStatus.Evaluating, DebateStatus.Evaluated
        };
        var query = _context.DebateRounds
            .Include(d => d.Group)
            .Where(d => visible.Contains(d.Status));

        if (groupId.HasValue)
        {
            query = query.Where(d => d.GroupId == groupId.Value);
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
        // Validate GroupId format
        if (!int.TryParse(dto.GroupId, out int groupId))
            return null;

        var group = await _context.Groups.FindAsync(groupId);
        if (group == null)
            return null;

        // Ensure dates are in UTC
        var startDate = dto.StartDate.Kind == DateTimeKind.Utc
            ? dto.StartDate
            : dto.StartDate.ToUniversalTime();
        var endDate = dto.EndDate.Kind == DateTimeKind.Utc
            ? dto.EndDate
            : dto.EndDate.ToUniversalTime();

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

        if (!string.IsNullOrEmpty(dto.Topic))
            debate.Topic = dto.Topic;

        debate.StartDate = dto.StartDate;
        debate.EndDate = dto.EndDate;
        debate.OverrideStatusByOwner(dto.Status); // legacy, removed in Phase 3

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
            Console.WriteLine($"Vote failed: Debate {debateId} not found or not active");
            return false;
        }

        // Check if user is a member of the group
        var isMember = debate.Group.GroupMembers.Any(gm => gm.UserId == userId);
        if (!isMember)
        {
            Console.WriteLine($"User {userId} is not a member of group {debate.GroupId}");
            return false;
        }

        // PATAISYTA: Check if user already voted FOR THIS SPECIFIC DEBATE
        var existingVote = await _context.Votes
            .FirstOrDefaultAsync(v => v.DebateRoundId == debateId && v.UserId == userId);

        if (existingVote != null)
        {
            Console.WriteLine($"User {userId} already voted for debate {debateId}");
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
    
        Console.WriteLine($"Vote recorded: User {userId} voted {(isPro ? "PRO" : "CON")} for debate {debateId}");
    
        return true;
    }

    public async Task<List<ArgumentReadDto>> GetDebateArgumentsAsync(int debateId)
    {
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