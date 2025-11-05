using DebateLeague.Application.DTOs.AIResult;
using DebateLeague.Application.DTOs.Argument;
using DebateLeague.Application.DTOs.DebateRound;
using DebateLeague.Application.Interfaces;
using DebateLeague.Domain.Entities;

namespace DebateLeague.Application.Services;

public class DebateService : IDebateService
{
    public Task<List<DebateRound>> GetActiveDebatesAsync()
    {
        // Placeholder - will implement with repository later
        return Task.FromResult(new List<DebateRound>());
    }

    public Task<DebateRoundReadDto?> GetDebateByIdAsync(int id)
    {
        throw new NotImplementedException();
    }

    public Task<DebateRoundReadDto?> CreateDebateAsync(DebateRoundCreateDto dto)
    {
        throw new NotImplementedException();
    }

    public Task<DebateRoundReadDto?> UpdateDebateAsync(int id, DebateRoundUpdateDto dto)
    {
        throw new NotImplementedException();
    }

    public Task<bool> DeleteDebateAsync(int id)
    {
        throw new NotImplementedException();
    }

    public Task<bool> CloseDebateAsync(int id)
    {
        throw new NotImplementedException();
    }

    public Task<List<ArgumentReadDto>> GetDebateArgumentsAsync(int debateId)
    {
        throw new NotImplementedException();
    }

    public Task<AIResultReadDto?> GetDebateResultAsync(int debateId)
    {
        throw new NotImplementedException();
    }
}