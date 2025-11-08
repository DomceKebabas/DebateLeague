namespace DebateLeague.Domain.Entities;

public class Vote
{
    public int Id { get; set; }
    public int DebateRoundId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public bool IsPro { get; set; }
    public DateTime VotedAt { get; set; } = DateTime.UtcNow;
    
    //navigation properties
    public User User { get; set; } = null!;
    public DebateRound DebateRound { get; set; } = null!;
}