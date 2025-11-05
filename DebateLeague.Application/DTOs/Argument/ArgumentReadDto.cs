namespace DebateLeague.Application.DTOs.Argument;

public class ArgumentReadDto
{
    public int Id { get; set; }
    public int DebateRoundId { get; set; }
    public string Content { get; set; } = string.Empty;
    public bool IsPro { get; set; } // true = pro, false = con
    public bool IsAI { get; set; } = false;
    public DateTime CreatedAt { get; set; }
    public string? UserId { get; set; } // nullable for AI arguments
    public string? Username { get; set; }
}