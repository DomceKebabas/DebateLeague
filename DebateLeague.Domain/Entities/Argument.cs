namespace DebateLeague.Domain.Entities;

public class Argument
{
    public int Id { get; set; }
    public int DebateRoundId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public bool IsPro { get; set; } // true = pro, false = con
    public bool IsAI { get; set; } = false;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DebateRound DebateRound { get; set; } = null!;
    public User? User { get; set; } 
}