namespace DebateLeague.Domain.Entities;

/// <summary>
/// A login session's long-lived token (decision D9). Only the SHA-256 hash of the token is stored,
/// so a database leak does not leak sessions. Each use replaces the token with a new one (rotation).
/// </summary>
public class RefreshToken
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string TokenHash { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }

    /// <summary>Set when the token was used (rotated), the user logged out, or a theft was detected.</summary>
    public DateTime? RevokedAt { get; set; }

    /// <summary>True if the token ended because it was exchanged for a new one (not by logout or theft).</summary>
    public bool WasRotated { get; set; }

    public User User { get; set; } = null!;
}
