using DebateLeague.Application.Interfaces;
using DebateLeague.Infrastructure.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenAI.Chat;

namespace DebateLeague.Infrastructure.AI;

/// <summary>
/// Scores debates with OpenAI (FeatureFlags:EnableAIEvaluation = true).
///
/// Each call has a timeout, asks for a JSON object, and is retried a few times. If it still
/// fails, the exception propagates: the evaluation service puts the debate back in the queue
/// and the worker tries again later. Fake (mock) scores are never substituted, because they
/// would end up on the leaderboard as if a judge had produced them.
/// </summary>
public class OpenAIDebateScorer : IDebateScorer
{
    private const int MaxAttempts = 3;
    private static readonly TimeSpan CallTimeout = TimeSpan.FromSeconds(30);

    private readonly ChatClient _chat;
    private readonly ILogger<OpenAIDebateScorer> _logger;

    /// <summary>Wait between attempts; overridable so tests do not sleep.</summary>
    internal Func<int, TimeSpan> RetryDelay { get; set; } = attempt => TimeSpan.FromSeconds(Math.Pow(2, attempt));

    public OpenAIDebateScorer(IOptions<OpenAIOptions> options, ILogger<OpenAIDebateScorer> logger)
    {
        _chat = new ChatClient(options.Value.Model, options.Value.ApiKey);
        _logger = logger;
    }

    public Task<TeamScores> ScoreTeamsAsync(string topic, IReadOnlyList<ScoringArgument> arguments, CancellationToken ct) =>
        WithRetriesAsync("team scoring", EvaluationPrompts.TeamEvaluation(topic, arguments),
            EvaluationResponseParser.ParseTeamScores, ct);

    public Task<ParticipantScores> ScoreParticipantAsync(
        string topic, string userId, IReadOnlyList<ScoringArgument> arguments, CancellationToken ct) =>
        WithRetriesAsync($"scoring of {userId}", EvaluationPrompts.ParticipantEvaluation(topic, userId, arguments),
            EvaluationResponseParser.ParseParticipantScores, ct);

    private async Task<T> WithRetriesAsync<T>(string what, string prompt, Func<string, T> parse, CancellationToken ct)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                var reply = await CompleteAsync(prompt, ct);
                return parse(reply);
            }
            catch (Exception ex) when (attempt < MaxAttempts && !ct.IsCancellationRequested)
            {
                _logger.LogWarning(ex, "OpenAI {What} failed (attempt {Attempt} of {Max}); retrying", what, attempt, MaxAttempts);
                await Task.Delay(RetryDelay(attempt), ct);
            }
        }
    }

    private async Task<string> CompleteAsync(string prompt, CancellationToken ct)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(CallTimeout);

        var options = new ChatCompletionOptions { ResponseFormat = ChatResponseFormat.CreateJsonObjectFormat() };
        ChatCompletion completion = await _chat.CompleteChatAsync(
            [new SystemChatMessage(EvaluationPrompts.System), new UserChatMessage(prompt)],
            options, timeout.Token);

        var text = completion.Content.Count > 0 ? completion.Content[0].Text : null;
        if (string.IsNullOrWhiteSpace(text))
            throw new FormatException("OpenAI returned an empty response.");
        return text;
    }
}
