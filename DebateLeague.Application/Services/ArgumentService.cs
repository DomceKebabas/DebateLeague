using DebateLeague.Application.Data;
using DebateLeague.Application.DTOs.Argument;
using DebateLeague.Application.Interfaces;
using DebateLeague.Domain.Entities;
using DebateLeague.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DebateLeague.Application.Services;

public class ArgumentService : IArgumentService
{
    private readonly DebateDbContext _context;
    private readonly ITurnService _turnService;
    private readonly IServiceScopeFactory _scopeFactory;

    public ArgumentService(DebateDbContext context, ITurnService turnService, IServiceScopeFactory scopeFactory)
    {
        _context = context;
        _turnService = turnService;
        _scopeFactory = scopeFactory;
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

        // CRITICAL: Check if it's the user's turn
        var isUsersTurn = await _turnService.IsUsersTurnAsync(dto.DebateRoundId, dto.UserId ?? string.Empty);
        if (!isUsersTurn)
        {
            throw new InvalidOperationException("It's not your turn to submit an argument");
        }

        // Check if user has already submitted an argument
        var existingArgument = await _context.Arguments
            .FirstOrDefaultAsync(a =>
                a.DebateRoundId == dto.DebateRoundId &&
                a.UserId == dto.UserId);

        if (existingArgument != null)
            throw new InvalidOperationException("You have already submitted your argument for this debate");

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

        // CRITICAL: Check if all members have submitted and trigger IMMEDIATE evaluation
        _ = Task.Run(async () =>
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var scopedContext = scope.ServiceProvider.GetRequiredService<DebateDbContext>();

                var allSubmitted = await CheckAllMembersSubmittedAsync(dto.DebateRoundId, scopedContext);
                if (allSubmitted)
                {
                    Console.WriteLine($"✅ All members submitted for debate {dto.DebateRoundId} - triggering IMMEDIATE evaluation");

                    var debateToEval = await scopedContext.DebateRounds.FindAsync(dto.DebateRoundId);
                    if (debateToEval != null && debateToEval.Status == DebateStatus.Active)
                    {
                        // PATAISYTA: DON'T change status yet, only after successful evaluation
                        
                        // TRIGGER IMMEDIATE EVALUATION
                        var aiService = scope.ServiceProvider.GetRequiredService<IAIService>();
                        var leaderboardService = scope.ServiceProvider.GetRequiredService<ILeaderboardService>();

                        Console.WriteLine($"🤖 Starting AI evaluation for debate {dto.DebateRoundId}");
                        var result = await aiService.EvaluateDebateAsync(dto.DebateRoundId);

                        if (result != null)
                        {
                            Console.WriteLine($"✅ Evaluation complete - PRO: {result.ProScore}, CON: {result.ConScore}");
                            
                            // PATAISYTA: Change status to Evaluated ONLY after successful evaluation
                            var debateAfterEval = await scopedContext.DebateRounds.FindAsync(dto.DebateRoundId);
                            if (debateAfterEval != null)
                            {
                                debateAfterEval.Status = DebateStatus.Evaluated;
                                await scopedContext.SaveChangesAsync();
                                Console.WriteLine($"✅ Debate {dto.DebateRoundId} status changed to Evaluated");
                            }
                            
                            // Update leaderboard
                            await leaderboardService.UpdateUserStatsAfterDebateAsync(dto.DebateRoundId);
                            Console.WriteLine($"✅ Leaderboard updated for debate {dto.DebateRoundId}");
                        }
                        else
                        {
                            Console.WriteLine($"❌ Evaluation failed for debate {dto.DebateRoundId}");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Auto-evaluation failed: {ex.GetType().Name} - {ex.Message}");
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

    private async Task<bool> CheckAllMembersSubmittedAsync(int debateId, DebateDbContext? context = null)
    {
        var dbContext = context ?? _context;

        var teams = await dbContext.Teams
            .Include(t => t.Members)
            .Where(t => t.DebateRoundId == debateId)
            .ToListAsync();

        if (!teams.Any()) return false;

        var totalMembers = teams.SelectMany(t => t.Members).Count();
        var submittedCount = await dbContext.Arguments
            .Where(a => a.DebateRoundId == debateId && !a.IsAI)
            .Select(a => a.UserId)
            .Distinct()
            .CountAsync();

        Console.WriteLine($"📊 Debate {debateId}: {submittedCount}/{totalMembers} members submitted");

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

        // CRITICAL: Check if it's still the user's turn when updating
        var isUsersTurn = await _turnService.IsUsersTurnAsync(argument.DebateRoundId, userId);
        if (!isUsersTurn)
        {
            throw new InvalidOperationException("You can only update your argument during your turn");
        }

        // Get user's team member info to check word limits
        var teamMember = await _context.TeamMembers
            .Include(tm => tm.Team)
            .FirstOrDefaultAsync(tm =>
                tm.UserId == userId &&
                tm.Team.DebateRoundId == argument.DebateRoundId);

        if (teamMember == null)
            throw new InvalidOperationException("You are not part of this debate");

        // Calculate old and new word counts
        var oldWordCount = CountWords(argument.Content);
        var newWordCount = CountWords(dto.Content);
        var wordCountDifference = newWordCount - oldWordCount;

        // Check if update would exceed personal word limit
        if (newWordCount > teamMember.WordsAllocated)
            throw new InvalidOperationException(
                $"Updated argument exceeds your word limit. Used: {newWordCount}, Limit: {teamMember.WordsAllocated}");

        // Check if update would exceed team word limit
        var team = teamMember.Team;
        var newTeamTotal = team.TotalWordsUsed + wordCountDifference;

        if (newTeamTotal > team.WordLimit)
            throw new InvalidOperationException(
                $"Updated argument exceeds team word limit. Would use: {newTeamTotal}, Limit: {team.WordLimit}");

        // Update the argument content
        argument.Content = dto.Content;

        // Update word usage counts
        teamMember.WordsUsed += wordCountDifference;
        team.TotalWordsUsed += wordCountDifference;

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

        // CRITICAL: Check if it's the user's turn when deleting
        var isUsersTurn = await _turnService.IsUsersTurnAsync(argument.DebateRoundId, userId);
        if (!isUsersTurn)
        {
            throw new InvalidOperationException("You can only delete your argument during your turn");
        }

        // Get user's team member info to update word counts
        var teamMember = await _context.TeamMembers
            .Include(tm => tm.Team)
            .FirstOrDefaultAsync(tm =>
                tm.UserId == userId &&
                tm.Team.DebateRoundId == argument.DebateRoundId);

        if (teamMember != null)
        {
            // Calculate word count of the deleted argument
            var wordCount = CountWords(argument.Content);

            // Decrement word usage
            teamMember.WordsUsed -= wordCount;
            teamMember.Team.TotalWordsUsed -= wordCount;

            // Ensure counts don't go negative
            if (teamMember.WordsUsed < 0) teamMember.WordsUsed = 0;
            if (teamMember.Team.TotalWordsUsed < 0) teamMember.Team.TotalWordsUsed = 0;
        }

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