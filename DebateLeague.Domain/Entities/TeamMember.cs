namespace DebateLeague.Domain.Entities;

public class TeamMember
{
    public int Id { get; set; }
    public int TeamId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public bool IsLeader { get; set; } = false;
    public int TurnOrder {  get; set; } // 1, 2, 3
    public int WordsUsed { get; set; } = 0;
    public int WordsAllocated { get; set; } = 300;
    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
    
    //Navigation properties
    public User User  { get; set; } = null!;
    public Team Team { get; set; } = null!;
}