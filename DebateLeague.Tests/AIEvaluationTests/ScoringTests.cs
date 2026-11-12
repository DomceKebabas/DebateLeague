using DebateLeague.Application.Interfaces;
using DebateLeague.Infrastructure.AI;

namespace DebateLeague.Tests.AIEvaluationTests;

/// <summary>Response parsing and the mock scorer. Never calls OpenAI.</summary>
public class ScoringTests
{
    [Fact]
    public void ParseTeamScores_ReadsJsonInsideMarkdownFences()
    {
        var scores = EvaluationResponseParser.ParseTeamScores("""
            ```json
            { "proScore": 720, "conScore": 480, "summary": "PRO rebutted better." }
            ```
            """);

        Assert.Equal(new TeamScores(720, 480, "PRO rebutted better."), scores);
    }

    [Fact]
    public void ParseTeamScores_ClampsOutOfRangeScores()
    {
        var scores = EvaluationResponseParser.ParseTeamScores("""{ "proScore": 5000, "conScore": -20, "summary": "" }""");

        Assert.Equal((1000, 0), (scores.ProScore, scores.ConScore));
    }

    [Fact]
    public void ParseParticipantScores_ClampsEachCategoryToItsRange_AndToleratesStringNumbers()
    {
        var scores = EvaluationResponseParser.ParseParticipantScores("""
            { "contentScore": 999, "structureScore": "150", "styleScore": 210.4, "teamworkScore": -5,
              "contentFeedback": "c", "structureFeedback": "s", "styleFeedback": "st", "teamworkFeedback": "t",
              "strengths": "x", "improvementAreas": "y" }
            """);

        Assert.Equal((400, 150, 200, 0), (scores.ContentScore, scores.StructureScore, scores.StyleScore, scores.TeamworkScore));
        Assert.Equal(750, scores.TotalScore);
    }

    [Theory]
    [InlineData("not json at all")]
    [InlineData("""{ "conScore": 1, "summary": "missing proScore" }""")]
    [InlineData("""{ "proScore": "high", "conScore": 1 }""")]
    public void ParseTeamScores_OnMalformedOutput_ThrowsFormatException(string reply)
    {
        Assert.Throws<FormatException>(() => EvaluationResponseParser.ParseTeamScores(reply));
    }

    [Fact]
    public async Task MockScorer_IsDeterministicPerUser_AndWithinRanges()
    {
        var scorer = new MockDebateScorer();
        var args = new List<ScoringArgument> { new("user-1", "alice", true, "x") };

        var first = await scorer.ScoreParticipantAsync("t", "user-1", args, CancellationToken.None);
        var second = await new MockDebateScorer().ScoreParticipantAsync("t", "user-1", args, CancellationToken.None);

        Assert.Equal(first, second);
        Assert.InRange(first.ContentScore, 250, 399);
        Assert.InRange(first.StructureScore, 120, 199);
        Assert.InRange(first.TotalScore, 610, 996);
    }
}
