
using DebateLeague.Application.DTOs.Argument;
using DebateLeague.Application.Interfaces;
using DebateLeague.Domain.Entities;
using DebateLeague.Domain.Exceptions;
using DebateLeague.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DebateLeague.Application.Services;

public class ArgumentService : IArgumentService
{
    private readonly IAppDbContext _context;
    private readonly ITurnService _turnService;
    private readonly IEvaluationQueue _evaluationQueue;
    private readonly ICurrentUser _currentUser;
    private readonly ILogger<ArgumentService> _logger;

    public ArgumentService(
        IAppDbContext context,
        ITurnService turnService,
        IEvaluationQueue evaluationQueue,
        ICurrentUser currentUser,
        ILogger<ArgumentService> logger)
    {
        _context = context;
        _turnService = turnService;
        _evaluationQueue = evaluationQueue;
        _currentUser = currentUser;
        _logger = logger;
    }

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

        var isUsersTurn = await _turnService.IsUsersTurnAsync(dto.DebateRoundId, dto.UserId ?? string.Empty);
        if (!isUsersTurn)
        {
            throw new DomainException("It's not your turn to submit an argument");
        }

        var existingArgument = await _context.Arguments
            .FirstOrDefaultAsync(a =>
                a.DebateRoundId == dto.DebateRoundId &&
                a.UserId == dto.UserId);

        if (existingArgument != null)
            throw new DomainException("You have already submitted your argument for this debate");

        var teamMember = await _context.TeamMembers
            .Include(tm => tm.Team)
            .FirstOrDefaultAsync(tm =>
                tm.UserId == dto.UserId &&
                tm.Team.DebateRoundId == dto.DebateRoundId);

        if (teamMember == null)
            throw new DomainException("You are not part of this debate");

        // Enforces the personal and team word budgets (throws DomainException if exceeded).
        teamMember.SpendWords(CountWords(dto.Content));

        var argument = new Argument
        {
            DebateRoundId = dto.DebateRoundId,
            UserId = dto.UserId ?? string.Empty,
            Content = dto.Content,
            IsPro = teamMember.Team.IsPro,
            IsAI = false,
            CreatedAt = DateTime.UtcNow
        };

        _context.Arguments.Add(argument);
        await _context.SaveChangesAsync();
        
        var currentTurn = await _turnService.GetCurrentTurnAsync(dto.DebateRoundId);
        if (currentTurn != null && currentTurn.UserId == dto.UserId)
        {
            await _turnService.CompleteTurnAsync(currentTurn.Id);
        }

        // Once everyone has argued, queue the debate. The evaluation worker is the only thing
        // that evaluates (decision D3), so this can never trigger a second, racing evaluation.
        if (await CheckAllMembersSubmittedAsync(dto.DebateRoundId))
        {
            debate.MarkAwaitingEvaluation();
            await _context.SaveChangesAsync();
            _evaluationQueue.Enqueue(debate.Id);
        }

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
        var dbContext = _context;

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

        _logger.LogInformation("Debate {DebateId}: {Submitted}/{Members} members submitted", debateId, submittedCount, totalMembers);

        return submittedCount >= totalMembers;
    }

    public async Task<ArgumentReadDto?> GetArgumentByIdAsync(int id)
    {
        var argument = await _context.Arguments
            .Include(a => a.User)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (argument == null)
            return null;

        await GroupAccess.EnsureDebateMemberAsync(_context, argument.DebateRoundId, _currentUser.UserId);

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

        var isUsersTurn = await _turnService.IsUsersTurnAsync(argument.DebateRoundId, userId);
        if (!isUsersTurn)
        {
            throw new DomainException("You can only update your argument during your turn");
        }

        var teamMember = await _context.TeamMembers
            .Include(tm => tm.Team)
            .FirstOrDefaultAsync(tm =>
                tm.UserId == userId &&
                tm.Team.DebateRoundId == argument.DebateRoundId);

        if (teamMember == null)
            throw new DomainException("You are not part of this debate");

        // Validates both budgets before changing anything (throws DomainException if exceeded).
        teamMember.ReplaceWords(CountWords(argument.Content), CountWords(dto.Content));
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

        var isUsersTurn = await _turnService.IsUsersTurnAsync(argument.DebateRoundId, userId);
        if (!isUsersTurn)
        {
            throw new DomainException("You can only delete your argument during your turn");
        }

        var teamMember = await _context.TeamMembers
            .Include(tm => tm.Team)
            .FirstOrDefaultAsync(tm =>
                tm.UserId == userId &&
                tm.Team.DebateRoundId == argument.DebateRoundId);

        teamMember?.RefundWords(CountWords(argument.Content));

        _context.Arguments.Remove(argument);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<List<ArgumentReadDto>> GetArgumentsByDebateAsync(int debateRoundId)
    {
        await GroupAccess.EnsureDebateMemberAsync(_context, debateRoundId, _currentUser.UserId);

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