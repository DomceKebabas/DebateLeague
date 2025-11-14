namespace DebateLeague.Application.DTOs.Evaluation;

public class IndividualEvaluationReadDto
{
    public int Id { get; set; }
    public int DebateRoundId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public int ContentScore { get; set; }
    public int StructureScore { get; set; }
    public int StyleScore { get; set; }
    public int TeamworkScore { get; set; }
    public int TotalScore { get; set; }
    public int PointsGained { get; set; } // For leaderboard
    public string ContentFeedback { get; set; } = string.Empty;
    public string StructureFeedback { get; set; } = string.Empty;
    public string StyleFeedback { get; set; } = string.Empty;
    public string TeamworkFeedback { get; set; } = string.Empty;
    public string Strengths { get; set; } = string.Empty;
    public string ImprovementAreas { get; set; } = string.Empty;
}