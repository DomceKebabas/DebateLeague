using DebateLeague.Application.Data;
using DebateLeague.Application.DTOs.Argument;
using DebateLeague.Application.Interfaces;
using DebateLeague.Domain.Entities;
using DebateLeague.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace DebateLeague.Application.Services;

public class ArgumentService : IArgumentService
{
    private readonly DebateDbContext _context;
    private readonly ITurnService _turnService;

    public ArgumentService(DebateDbContext context, ITurnService turnService)
    {
        _context = context;
        _turnService = turnService;
    }

    // Helper method to count words
    private int CountWords(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return 0;
        
        var words = text.Trim().Split(new[] { ' ', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
        return words.Length;
    }

    public async Task<ArgumentReadDto?> CreateArgumentAsync(ArgumentCreateDto dto)
    {
        var debate = await _context.DebateRounds.FindAsync(dto.DebateRoundId);
        
        if (debate == null || debate.Status != DebateStatus.Active)
            return null;

        // Get user's team member info to check word limits
        var teamMember = await _context.TeamMembers
            .Include(tm => tm.Team)
            .FirstOrDefaultAsync(tm => 
                tm.UserId == dto.UserId && 
                tm.Team.DebateRoundId == dto.DebateRoundId);
        
        if (teamMember == null)
            throw new InvalidOperationException("You are not part of this debate");
        
        // Count words in the argument
        var wordCount = CountWords(dto.Content);
        
        // Check personal word limit
        if (wordCount > teamMember.WordsAllocated)
            throw new InvalidOperationException(
                $"Argument exceeds your word limit. Used: {wordCount}, Limit: {teamMember.WordsAllocated}");
        
        // Check team word limit
        var team = teamMember.Team;
        var wordsRemaining = team.WordLimit - team.TotalWordsUsed;
        
        if (wordCount > wordsRemaining)
            throw new InvalidOperationException(
                $"Argument exceeds team word limit. Needed: {wordCount}, Remaining: {wordsRemaining}");

        var argument = new Argument
        {
            DebateRoundId = dto.DebateRoundId,
            UserId = dto.UserId ?? string.Empty,
            Content = dto.Content,
            IsPro = dto.IsPro,
            IsAI = dto.IsAI,
            CreatedAt = DateTime.UtcNow
        };

        _context.Arguments.Add(argument);

        // Update word usage - accumulate instead of overwrite
        teamMember.WordsUsed += wordCount;
        team.TotalWordsUsed += wordCount;
        
        await _context.SaveChangesAsync();
        
        // Complete turn
        var currentTurn = await _turnService.GetCurrentTurnAsync(dto.DebateRoundId);
        if (currentTurn != null && currentTurn.UserId == dto.UserId)
        {
            await _turnService.CompleteTurnAsync(currentTurn.Id);
        }

        // Check if all members have submitted (trigger auto-evaluation)
        // Note: This is a fire-and-forget task. Errors are logged but not propagated.
        // For production, consider using a background job queue (Hangfire, etc.)
        _ = Task.Run(async () =>
        {
            try
            {
                var allSubmitted = await CheckAllMembersSubmittedAsync(dto.DebateRoundId);
                if (allSubmitted)
                {
                    Console.WriteLine($"All members submitted for debate {dto.DebateRoundId} - triggering evaluation");

                    var debateToEval = await _context.DebateRounds.FindAsync(dto.DebateRoundId);
                    if (debateToEval != null && debateToEval.Status == DebateStatus.Active)
                    {
                        debateToEval.Status = DebateStatus.Evaluated;
                        await _context.SaveChangesAsync();
                        Console.WriteLine($"Debate {dto.DebateRoundId} marked for evaluation");
                    }
                }
            }
            catch (ObjectDisposedException ex)
            {
                Console.WriteLine($"Auto-evaluation check failed - DbContext disposed: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Auto-evaluation check failed: {ex.GetType().Name} - {ex.Message}");
                Console.WriteLine($"Stack trace: {ex.StackTrace}");
            }
        });

        var user = await _context.Users.FindAsync(dto.UserId);

        return new ArgumentReadDto
        {
            Id = argument.Id,
            DebateRoundId = argument.DebateRoundId,
            Content = argument.Content,
            IsPro = argument.IsPro,
            IsAI = argument.IsAI,
            CreatedAt = argument.CreatedAt,
            UserId = argument.UserId,
            Username = user?.Username
        };
    }

    private async Task<bool> CheckAllMembersSubmittedAsync(int debateId)
    {
        var teams = await _context.Teams
            .Include(t => t.Members)
            .Where(t => t.DebateRoundId == debateId)
            .ToListAsync();
        
        if (!teams.Any()) return false;
        
        var totalMembers = teams.SelectMany(t => t.Members).Count();
        var submittedCount = await _context.Arguments
            .Where(a => a.DebateRoundId == debateId && !a.IsAI)
            .Select(a => a.UserId)
            .Distinct()
            .CountAsync();
        
        return submittedCount >= totalMembers;
    }

    public async Task<ArgumentReadDto?> GetArgumentByIdAsync(int id)
    {
        var argument = await _context.Arguments
            .Include(a => a.User)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (argument == null)
            return null;

        return new ArgumentReadDto
        {
            Id = argument.Id,
            DebateRoundId = argument.DebateRoundId,
            Content = argument.Content,
            IsPro = argument.IsPro,
            IsAI = argument.IsAI,
            CreatedAt = argument.CreatedAt,
            UserId = argument.UserId,
            Username = argument.User?.Username
        };
    }

    public async Task<ArgumentReadDto?> UpdateArgumentAsync(int id, string userId, ArgumentUpdateDto dto)
    {
        var argument = await _context.Arguments
            .Include(a => a.User)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (argument == null || argument.UserId != userId)
            return null;

        var debate = await _context.DebateRounds.FindAsync(argument.DebateRoundId);
        if (debate == null || debate.Status != DebateStatus.Active)
            return null;

        argument.Content = dto.Content;
        await _context.SaveChangesAsync();

        return new ArgumentReadDto
        {
            Id = argument.Id,
            DebateRoundId = argument.DebateRoundId,
            Content = argument.Content,
            IsPro = argument.IsPro,
            IsAI = argument.IsAI,
            CreatedAt = argument.CreatedAt,
            UserId = argument.UserId,
            Username = argument.User?.Username
        };
    }

    public async Task<bool> DeleteArgumentAsync(int id, string userId)
    {
        var argument = await _context.Arguments.FindAsync(id);

        if (argument == null || argument.UserId != userId)
            return false;

        var debate = await _context.DebateRounds.FindAsync(argument.DebateRoundId);
        if (debate == null || debate.Status != DebateStatus.Active)
            return false;

        _context.Arguments.Remove(argument);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<List<ArgumentReadDto>> GetArgumentsByDebateAsync(int debateRoundId)
    {
        var arguments = await _context.Arguments
            .Include(a => a.User)
            .Where(a => a.DebateRoundId == debateRoundId)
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
}