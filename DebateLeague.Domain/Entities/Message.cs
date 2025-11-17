namespace DebateLeague.Domain.Entities;

public class Message
{
    public int  Id { get; set; }
    public int GroupId { get; set; }
    public int? DebateRoundId { get; set; }  // Optional: null for general group chat, set for debate-specific messages
    public string Content { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public DateTime SentAt { get; set; } =  DateTime.UtcNow;

    //navigation properties
    public Group Group { get; set; } = null!;
    public DebateRound? DebateRound { get; set; }
    public User User { get; set; } = null!;
}