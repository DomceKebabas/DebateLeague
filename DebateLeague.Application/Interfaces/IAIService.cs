using DebateLeague.Application.DTOs.AIResult;
using DebateLeague.Application.DTOs.Evaluation;

namespace DebateLeague.Application.Interfaces;

public interface IAIService
{
    Task<AIResultReadDto?> EvaluateDebateAsync(int debateRoundId);
    Task<List<IndividualEvaluationReadDto>> EvaluateIndividualsAsync(int debateRoundId);
    Task<IndividualEvaluationReadDto?> GetIndividualEvaluationAsync(int debateId, string userId);
}