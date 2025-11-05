using DebateLeague.Application.DTOs.AIResult;
using DebateLeague.Application.Interfaces;

namespace DebateLeague.Application.Services;

public class AIService : IAIService
{
    public Task<AIResultReadDto?> EvaluateDebateAsync(int debateRoundId)
    {
        throw new NotImplementedException();
    }

    public Task<string> GenerateArgumentAsync(string topic, bool isPro)
    {
        throw new NotImplementedException();
    }

    public Task<List<string>> SuggestQuestionsAsync(string topic)
    {
        throw new NotImplementedException();
    }
}