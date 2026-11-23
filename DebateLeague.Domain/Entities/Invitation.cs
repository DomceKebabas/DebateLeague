namespace DebateLeague.Domain.Entities;

public class Invitation
{
    public int Id { get; set; }
    public int GroupId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string CreatedById { get; set; } = string.Empty;

    /// <summary>
    /// Set for an invite-by-username: only this user can accept it. Null for a shareable code
    /// that anyone can use once.
    /// </summary>
    public string? InvitedUserId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAt { get; set; }
    public bool IsUsed { get; set; } = false;
    public string? UsedById { get; set; } 
    public DateTime UsedAt { get; set; }
    
    //Navigation properties
    public Group Group { get; set; } = null!;
    public User CreatedBy { get; set; } = null!;
    public User? UsedBy { get; set; }
}