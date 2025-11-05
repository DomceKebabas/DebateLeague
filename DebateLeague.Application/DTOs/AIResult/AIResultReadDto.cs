namespace DebateLeague.Application.DTOs.AIResult;

public class AIResultReadDto
{
    public int Id { get; set; }
    public int DebateRoundId { get; set; }
    public string Summary { get; set; } = string.Empty;
    public int ProScore { get; set; }
    public int ConScore { get; set; }
    public DateTime CreatedAt { get; set; }
}