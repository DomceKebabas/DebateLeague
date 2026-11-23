using DebateLeague.Application.Interfaces;
using DebateLeague.Infrastructure.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenAI.Chat;

namespace DebateLeague.Infrastructure.AI;

/// <summary>
/// Scores debates with OpenAI (FeatureFlags:EnableAIEvaluation = true).
///
/// Kept from the pre-Phase-2 behavior: if a call fails or returns unparseable output, the
/// scorer falls back to <see cref="MockDebateScorer"/> so a debate still finishes.
/// KNOWN ISSUE for Phase 4 (AI robustness): silently substituting mock scores in production
/// is wrong; Phase 4 replaces this with retries + structured output, and an explicit failure.
/// </summary>
public class OpenAIDebateScorer : IDebateScorer
{
    private static readonly TimeSpan CallTimeout = TimeSpan.FromSeconds(30);

    private readonly ChatClient _chat;
    private readonly MockDebateScorer _fallback = new();
    private readonly ILogger<OpenAIDebateScorer> _logger;

    public OpenAIDebateScorer(IOptions<OpenAIOptions> options, ILogger<OpenAIDebateScorer> logger)
    {
        _chat = new ChatClient(options.Value.Model, options.Value.ApiKey);
        _logger = logger;
    }

    public async Task<TeamScores> ScoreTeamsAsync(string topic, IReadOnlyList<ScoringArgument> arguments, CancellationToken ct)
    {
        try
        {
            var reply = await CompleteAsync(EvaluationPrompts.TeamEvaluation(topic, arguments), ct);
            return EvaluationResponseParser.ParseTeamScores(reply);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "OpenAI team scoring failed; falling back to mock scores");
            return await _fallback.ScoreTeamsAsync(topic, arguments, ct);
        }
    }

    public async Task<ParticipantScores> ScoreParticipantAsync(
        string topic, string userId, IReadOnlyList<ScoringArgument> arguments, CancellationToken ct)
    {
        try
        {
            var reply = await CompleteAsync(EvaluationPrompts.ParticipantEvaluation(topic, userId, arguments), ct);
            return EvaluationResponseParser.ParseParticipantScores(reply);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "OpenAI participant scoring failed for {UserId}; falling back to mock scores", userId);
            return await _fallback.ScoreParticipantAsync(topic, userId, arguments, ct);
        }
    }

    private async Task<string> CompleteAsync(string prompt, CancellationToken ct)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(CallTimeout);

        ChatCompletion completion = await _chat.CompleteChatAsync([new UserChatMessage(prompt)], cancellationToken: timeout.Token);

        var text = completion.Content.Count > 0 ? completion.Content[0].Text : null;
        if (string.IsNullOrWhiteSpace(text))
            throw new FormatException("OpenAI returned an empty response.");
        return text;
    }
}
