namespace DebateLeague.Domain.Entities;

public class User
{
    public string Id { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public int TotalScore { get; set; }
    public int Wins { get; set; } = 0;
    public int Losses { get; set; } = 0;
    public int TotalDebates { get; set; } = 0;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}