namespace DebateLeague.Domain.Entities;

public class Team
{
    public int Id { get; set; }
    public int DebateRoundId { get; set; }
    public bool IsPro { get; set; }
    /// <summary>Changed only through TeamMember's word methods, which enforce the budgets.</summary>
    public int TotalWordsUsed { get; private set; } = 0;
    public int WordLimit { get; set; } = 1000;
    public DateTime CreatedAt { get; set; } =  DateTime.UtcNow;
    
    //Navigation properties
    public DebateRound DebateRound { get; set; } = null!;
    public ICollection<TeamMember> Members { get; set; } = new List<TeamMember>();

    internal void SetTotalWordsUsed(int total) => TotalWordsUsed = total;
}