using DebateLeague.Application.DTOs.Turn;

namespace DebateLeague.Application.Interfaces;

public interface ITurnService
{
    Task<TurnReadDto?> InitializeFirstTurnAsync(int debateId);
    Task<TurnReadDto?> GetCurrentTurnAsync(int debateId);
    Task<List<TurnReadDto>> GetTurnHistoryAsync(int debateId);
    Task<bool> CompleteTurnAsync(int turnId);
    Task<bool> SkipTurnAsync(int turnId);
    Task<TurnReadDto?> AdvanceToNextTurnAsync(int debateId);
    Task<bool> IsUsersTurnAsync(int debateId, string userId);
}