namespace DebateLeague.Application.DTOs.Question;

public class QuestionReadDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string Topic { get; set; } = string.Empty;
    public DateTime GivenAt { get; set; }
    public int DebateRoundId { get; set; }
    public string DebateRoundTopic { get; set; } = string.Empty;
}