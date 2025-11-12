namespace DebateLeague.Domain.Entities;

public class Turn
{
    public int Id { get; set; }
    public int DebateRoundId { get; set; }
    public int TeamMemberId { get; set; }
    public int TurnNumber { get; set; } // Global turn number (1, 2, 3, 4...)
    public DateTime TurnStartedAt { get; set; } = DateTime.UtcNow;
    public DateTime TurnExpiresAt { get; set; }
    public bool IsCompleted { get; set; } = false;
    public bool IsSkipped { get; set; } = false;
    public DateTime? CompletedAt { get; set; }
    
    // Navigation properties
    public DebateRound DebateRound { get; set; } = null!;
    public TeamMember TeamMember { get; set; } = null!;
}