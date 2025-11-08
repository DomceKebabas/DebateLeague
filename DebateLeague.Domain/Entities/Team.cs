namespace DebateLeague.Domain.Entities;

public class Team
{
    public int Id { get; set; }
    public int DebateRoundId { get; set; }
    public bool IsPro { get; set; }
    public int TotalWordsUsed { get; set; } = 0;
    public int WordLimit { get; set; } = 1000;
    public DateTime CreatedAt { get; set; } =  DateTime.UtcNow;
    
    //Navigation properties
    public DebateRound DebateRound { get; set; } = null!;
    public ICollection<TeamMember> Members { get; set; } = new List<TeamMember>();
}