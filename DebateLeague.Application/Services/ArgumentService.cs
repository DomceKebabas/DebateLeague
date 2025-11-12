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
    private readonly ITurnService  _turnService;

    public ArgumentService(DebateDbContext context,  ITurnService turnService)
    {
        _context = context;
        _turnService = turnService;
    }

    public async Task<ArgumentReadDto?> CreateArgumentAsync(ArgumentCreateDto dto)
    {
        var debate = await _context.DebateRounds.FindAsync(dto.DebateRoundId);
        
        if (debate == null || debate.Status != DebateStatus.Active)
            return null;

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
        await _context.SaveChangesAsync();
        
        var currentTurn = await _turnService.GetCurrentTurnAsync(dto.DebateRoundId);
        if (currentTurn != null && currentTurn.UserId == dto.UserId)
        {
            await _turnService.CompleteTurnAsync(currentTurn.Id);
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

        // Only allow updates if the debate is still active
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

        // Only allow deletion if the debate is still active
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