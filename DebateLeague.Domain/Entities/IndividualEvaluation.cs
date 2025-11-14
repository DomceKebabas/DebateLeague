namespace DebateLeague.Domain.Entities;

public class IndividualEvaluation
{
    public int Id { get; set; }
    public int DebateRoundId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public int ContentScore { get; set; } // Max 400 (40%)
    public int StructureScore { get; set; } // Max 200 (20%)
    public int StyleScore { get; set; } // Max 200 (20%)
    public int TeamworkScore { get; set; } // Max 200 (20%)
    public int TotalScore { get; set; } // Sum of above
    public string ContentFeedback { get; set; } = string.Empty;
    public string StructureFeedback { get; set; } = string.Empty;
    public string StyleFeedback { get; set; } = string.Empty;
    public string TeamworkFeedback { get; set; } = string.Empty;
    public string Strengths { get; set; } = string.Empty;
    public string ImprovementAreas { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    // Navigation properties
    public DebateRound DebateRound { get; set; } = null!;
    public User User { get; set; } = null!;
}