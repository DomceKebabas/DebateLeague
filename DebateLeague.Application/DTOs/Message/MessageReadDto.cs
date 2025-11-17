namespace DebateLeague.Application.DTOs.Message;

public class MessageReadDto
{
    public int Id { get; set; }
    public int GroupId { get; set; }
    public int? DebateRoundId { get; set; }  // Optional: null for general group chat, set for debate-specific messages
    public string GroupName { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public DateTime SentAt { get; set; }
}