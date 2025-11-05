namespace DebateLeague.Application.DTOs.Argument;

public class ArgumentCreateDto
{
    public int DebateRoundId { get; set; }
    public string Content { get; set; } = string.Empty;
    public bool IsPro { get; set; }
    public string? UserId { get; set; } // optional if AI-generated
    public bool IsAI { get; set; } = false;
}