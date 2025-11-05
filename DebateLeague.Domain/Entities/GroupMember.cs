namespace DebateLeague.Domain.Entities;

public class GroupMember
{
    public int Id { get; set; }
    public string UserId { get; set; } = null!;
    public int GroupId { get; set; }
    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
    
    //navigation properties
    public User User { get; set; } = null!;
    public Group Group { get; set; } = null!;
}