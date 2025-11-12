namespace DebateLeague.Application.DTOs.Turn;

public class TurnReadDto
{
    public int Id { get; set; }
    public int DebateRoundId { get; set; }
    public int TeamMemberId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public bool IsPro { get; set; }
    public bool IsLeaderTurn { get; set; }
    public int TurnNumber { get; set; }
    public DateTime TurnStartedAt { get; set; }
    public DateTime TurnExpiresAt { get; set; }
    public bool IsCompleted { get; set; }
    public bool IsSkipped { get; set; }
}