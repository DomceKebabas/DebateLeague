namespace DebateLeague.Application.DTOs.Argument;

public class ArgumentCreateDto
{
    public int DebateRoundId { get; set; }
    public string Content { get; set; } = string.Empty;

    // The author is the authenticated caller and the side is the caller's team in this debate
    // (both set by the server). Neither is read from the request body.
    [System.Text.Json.Serialization.JsonIgnore]
    public string? UserId { get; set; }
}