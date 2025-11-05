namespace DebateLeague.Domain.Entities;

public class Message
{
    public int  Id { get; set; }
    public int GroupId { get; set; }
    public string Content { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public DateTime SentAt { get; set; } =  DateTime.UtcNow;
    
    //navigation properties
    public Group Group { get; set; } = null!;
    public User User { get; set; } = null!;
}