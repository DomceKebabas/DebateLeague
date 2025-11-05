namespace DebateLeague.Application.DTOs.Message;

public class MessageCreateDto
{
    public int GroupId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
}