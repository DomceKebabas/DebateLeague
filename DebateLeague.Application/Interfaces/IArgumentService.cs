using DebateLeague.Application.DTOs.Argument;

namespace DebateLeague.Application.Interfaces;

public interface IArgumentService
{
    Task<ArgumentReadDto?> CreateArgumentAsync(ArgumentCreateDto dto);
    Task<ArgumentReadDto?> GetArgumentByIdAsync(int id);
    Task<ArgumentReadDto?> UpdateArgumentAsync(int id, string userId, ArgumentUpdateDto dto);
    Task<bool> DeleteArgumentAsync(int id, string userId);
    Task<List<ArgumentReadDto>> GetArgumentsByDebateAsync(int debateRoundId);
}