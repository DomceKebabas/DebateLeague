using System.Security.Cryptography;
using System.Text;
using DebateLeague.Application.Interfaces;

namespace DebateLeague.Infrastructure.AI;

/// <summary>
/// Offline scorer for development and tests (FeatureFlags:EnableAIEvaluation = false).
/// Fully deterministic: PRO always beats CON 650–550, and each participant's scores derive
/// from a stable hash of their user ID (string.GetHashCode is randomized per process,
/// so it is deliberately not used).
/// </summary>
public class MockDebateScorer : IDebateScorer
{
    public const int MockProScore = 650;
    public const int MockConScore = 550;

    public Task<TeamScores> ScoreTeamsAsync(string topic, IReadOnlyList<ScoringArgument> arguments, CancellationToken ct) =>
        Task.FromResult(new TeamScores(
            MockProScore,
            MockConScore,
            "Mock evaluation: PRO team presented stronger arguments with better evidence."));

    public Task<ParticipantScores> ScoreParticipantAsync(
        string topic, string userId, IReadOnlyList<ScoringArgument> arguments, CancellationToken ct)
    {
        var random = new Random(StableSeed(userId));
        return Task.FromResult(new ParticipantScores(
            ContentScore: random.Next(250, 400),
            StructureScore: random.Next(120, 200),
            StyleScore: random.Next(120, 200),
            TeamworkScore: random.Next(120, 200),
            ContentFeedback: "Mock feedback: Strong logical arguments with good evidence.",
            StructureFeedback: "Mock feedback: Well-organized and clear presentation.",
            StyleFeedback: "Mock feedback: Engaging and persuasive language.",
            TeamworkFeedback: "Mock feedback: Good support for team members.",
            Strengths: "Strong logic\nClear communication\nGood evidence",
            ImprovementAreas: "Could address counterarguments more\nVary argument structure"));
    }

    private static int StableSeed(string value) =>
        BitConverter.ToInt32(SHA256.HashData(Encoding.UTF8.GetBytes(value)), 0);
}
