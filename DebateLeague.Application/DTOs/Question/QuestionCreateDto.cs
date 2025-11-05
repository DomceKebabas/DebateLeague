namespace DebateLeague.Application.DTOs.Question;

public class QuestionCreateDto
{
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string Topic { get; set; } = string.Empty;
    public int DebateRoundId { get; set; }
}