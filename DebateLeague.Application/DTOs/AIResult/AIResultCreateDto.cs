namespace DebateLeague.Application.DTOs.AIResult;

public class AIResultCreateDto
{
    public int DebateRoundId { get; set; }
    public string Summary { get; set; } = string.Empty;
    public int ProScore { get; set; }
    public int ConScore { get; set; }
}