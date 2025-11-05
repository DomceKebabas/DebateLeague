using DebateLeague.Application.DTOs.AIResult;

namespace DebateLeague.Application.Interfaces;

public interface IAIService
{
    Task<AIResultReadDto?> EvaluateDebateAsync(int debateRoundId);
    Task<string> GenerateArgumentAsync(string topic, bool isPro);
    Task<List<string>> SuggestQuestionsAsync(string topic);
}