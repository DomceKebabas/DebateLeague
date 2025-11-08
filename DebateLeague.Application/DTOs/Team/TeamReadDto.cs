namespace DebateLeague.Application.DTOs.Team;

public class TeamReadDto
{
    public int Id { get; set; }
    public int DebateRoundId { get; set; }
    public bool IsPro { get; set; }
    public int TotalWordsUsed { get; set; } 
    public int WordLimit { get; set; }
    public List<TeamMemberReadDto> Members { get; set; } = new();
}