namespace DebateLeague.Domain.Entities;

public class Question
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string Topic { get; set; } = string.Empty;
    public DateTime GivenAt { get; set; } = DateTime.Now;
    public int DebateRoundId { get; set; }
    public DebateRound DebateRound { get; set; } = null!;

}