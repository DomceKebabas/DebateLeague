using System.ComponentModel.DataAnnotations;

namespace DebateLeague.Application.DTOs.Argument;

public class ArgumentCreateDto
{
    [Range(1, int.MaxValue)]
    public int DebateRoundId { get; set; }

    [Required, StringLength(10000)]
    public string Content { get; set; } = string.Empty;

    // The author is the authenticated caller and the side is the caller's team in this debate
    // (both set by the server). Neither is read from the request body.
    [System.Text.Json.Serialization.JsonIgnore]
    public string? UserId { get; set; }
}