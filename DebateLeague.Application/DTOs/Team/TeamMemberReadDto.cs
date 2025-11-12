namespace DebateLeague.Application.DTOs.Team;

public class TeamMemberReadDto
{
    public int Id { get; set; }
    public int TeamId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public bool IsLeader { get; set; } 
    public int TurnOrder {  get; set; } 
    public int WordsUsed { get; set; }
    public int WordsAllocated { get; set; }
    
}