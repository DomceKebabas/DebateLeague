using System.ComponentModel.DataAnnotations;

namespace DebateLeague.Application.DTOs.Message;

public class MessageCreateDto
{
    [Range(1, int.MaxValue)]
    public int GroupId { get; set; }
    public int? DebateRoundId { get; set; }  // Optional: null for general group chat, set for debate-specific messages
    public string UserId { get; set; } = string.Empty;
    [Required, StringLength(1000)]
    public string Content { get; set; } = string.Empty;
}