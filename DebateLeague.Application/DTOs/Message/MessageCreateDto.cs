namespace DebateLeague.Application.DTOs.Message;

public class MessageCreateDto
{
    public int GroupId { get; set; }
    public int? DebateRoundId { get; set; }  // Optional: null for general group chat, set for debate-specific messages
    public string UserId { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
}