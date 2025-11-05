namespace DebateLeague.Domain.Entities;

public class AIResult
{
    public int Id { get; set; }
    public int DebateRoundId { get; set; }
    public string Summary { get; set; } = string.Empty; // overall evaluation
    public int ProScore { get; set; } // points for pro side
    public int ConScore { get; set; } // points for con side
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DebateRound DebateRound { get; set; } = null!;
}