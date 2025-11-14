namespace DebateLeague.Application.DTOs.Leaderboard;

public class LeaderboardEntryDto
{
    public string UserId { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public int TotalScore { get; set; }
    public int Wins { get; set; }
    public int Losses { get; set; }
    public int TotalDebates { get; set; }
    public double WinRate { get; set; }
    public int AverageScore { get; set; }
    public int Rank { get; set; }
}