namespace DebateLeague.Application.Interfaces;

/// <summary>One submitted argument, as the scorer sees it.</summary>
public record ScoringArgument(string UserId, string Username, bool IsPro, string Content);

/// <summary>Team-level result: PRO and CON scores (0–1000) and a short summary.</summary>
public record TeamScores(int ProScore, int ConScore, string Summary);

/// <summary>One participant's scores (content 0–400, others 0–200) and feedback.</summary>
public record ParticipantScores(
    int ContentScore,
    int StructureScore,
    int StyleScore,
    int TeamworkScore,
    string ContentFeedback,
    string StructureFeedback,
    string StyleFeedback,
    string TeamworkFeedback,
    string Strengths,
    string ImprovementAreas)
{
    public int TotalScore => ContentScore + StructureScore + StyleScore + TeamworkScore;
}

/// <summary>
/// Scores a debate. Implementations live in Infrastructure: OpenAIDebateScorer (when
/// FeatureFlags:EnableAIEvaluation is true) and MockDebateScorer (dev/tests, no network).
/// Implementations must be pure: they only compute scores and never touch the database.
/// </summary>
public interface IDebateScorer
{
    Task<TeamScores> ScoreTeamsAsync(string topic, IReadOnlyList<ScoringArgument> arguments, CancellationToken ct);

    Task<ParticipantScores> ScoreParticipantAsync(
        string topic, string userId, IReadOnlyList<ScoringArgument> arguments, CancellationToken ct);
}
