namespace DebateLeague.Application.DTOs.DebateRound;

public class DebateRoundCreateDto
{
    public string Topic { get; set; } = null!;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public string GroupId { get; set; } = null!;
}