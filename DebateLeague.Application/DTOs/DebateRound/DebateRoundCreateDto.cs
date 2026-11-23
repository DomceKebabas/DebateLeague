using System.ComponentModel.DataAnnotations;

namespace DebateLeague.Application.DTOs.DebateRound;

public class DebateRoundCreateDto
{
    [Required, StringLength(300)]
    public string Topic { get; set; } = null!;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    [Range(1, int.MaxValue)]
    public int GroupId { get; set; }
}