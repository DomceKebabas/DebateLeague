using DebateLeague.Application.Data;
using DebateLeague.Application.DTOs.AIResult;
using DebateLeague.Application.DTOs.Argument;
using DebateLeague.Application.DTOs.DebateRound;
using DebateLeague.Application.Interfaces;
using DebateLeague.Domain.Entities;
using DebateLeague.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace DebateLeague.Application.Services;

public class DebateService : IDebateService
{
    private readonly DebateDbContext _context;

    public DebateService(DebateDbContext context)
    {
        _context = context;
    }

    public async Task<List<DebateRoundReadDto>> GetActiveDebatesAsync(int? groupId = null)
    {
        var query = _context.DebateRounds
            .Include(d => d.Group)
            .Where(d => d.Status == DebateStatus.Active);

        if (groupId.HasValue)
        {
            query = query.Where(d => d.GroupId == groupId.Value);
        }

        var debates = await query.ToListAsync();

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
        var now = DateTime.UtcNow;
        var startDate = dto.StartDate.Kind == DateTimeKind.Utc
            ? dto.StartDate
            : dto.StartDate.ToUniversalTime();
        var endDate = dto.EndDate.Kind == DateTimeKind.Utc
            ? dto.EndDate
            : dto.EndDate.ToUniversalTime();

        // Validate date range
        if (endDate <= startDate)
            return null; // Invalid: end date must be after start date

        // Log for debugging
        Console.WriteLine($"Creating debate - Now: {now}, Start: {startDate}, End: {endDate}");

        // Determine status based on dates with 5-second grace period for timing issues
        DebateStatus status;
        var gracePeriod = TimeSpan.FromSeconds(5);

        if (startDate <= now.Add(gracePeriod) && endDate > now)
        {
            status = DebateStatus.Active;
            Console.WriteLine("Status set to Active");
        }
        else if (startDate > now.Add(gracePeriod))
        {
            status = DebateStatus.Upcoming;
            Console.WriteLine("Status set to Upcoming");
        }
        else
        {
            status = DebateStatus.Closed;
            Console.WriteLine("Status set to Closed");
        }

        var debate = new DebateRound
        {
            Topic = dto.Topic,
            StartDate = startDate,
            EndDate = endDate,
            Status = status,
            GroupId = groupId,
            Result = string.Empty
        };

        _context.DebateRounds.Add(debate);
        await _context.SaveChangesAsync();

        Console.WriteLine($"Debate created with ID: {debate.Id}, Status: {debate.Status}");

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
        debate.Status = dto.Status;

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

    public async Task<List<Vote>> GetDebateVotesAsync(int debateId)
    {
        return await _context.Votes
            .Include(v => v.User)
            .Where(v => v.DebateRoundId == debateId)
            .ToListAsync();
    }
}