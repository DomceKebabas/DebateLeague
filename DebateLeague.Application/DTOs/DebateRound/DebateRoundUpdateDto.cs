using DebateLeague.Domain.Enums;

namespace DebateLeague.Application.DTOs.DebateRound;

public class DebateRoundUpdateDto
{
    public string? Topic { get; set; } = null!;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public DebateStatus Status { get; set; }
}