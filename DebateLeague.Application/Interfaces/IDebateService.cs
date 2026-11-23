using DebateLeague.Application.DTOs.AIResult;
using DebateLeague.Application.DTOs.Argument;
using DebateLeague.Application.DTOs.DebateRound;
using DebateLeague.Application.DTOs.Vote;

namespace DebateLeague.Application.Interfaces;

public interface IDebateService
{
    /// <summary>Moves Upcoming debates whose start date has arrived to Active (worker only). Returns how many.</summary>
    Task<int> ActivateStartedDebatesAsync(CancellationToken ct = default);
    Task<List<DebateRoundReadDto>> GetActiveDebatesAsync(int? groupId = null);
    Task<DebateRoundReadDto?> GetDebateByIdAsync(int id);
    Task<DebateRoundReadDto?> CreateDebateAsync(DebateRoundCreateDto dto);
    Task<DebateRoundReadDto?> UpdateDebateAsync(int id, DebateRoundUpdateDto dto, string? userId = null);
    Task<bool> DeleteDebateAsync(int id, string? userId = null);
    Task<bool> VoteOnDebateAsync(int debateId, string userId, bool isPro);
    Task<List<ArgumentReadDto>> GetDebateArgumentsAsync(int debateId);
    Task<AIResultReadDto?> GetDebateResultAsync(int debateId);
    Task<List<VoteReadDto>> GetDebateVotesAsync(int debateId);
}