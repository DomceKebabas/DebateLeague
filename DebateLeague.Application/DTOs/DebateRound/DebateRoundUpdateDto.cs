using DebateLeague.Domain.Enums;

using System.ComponentModel.DataAnnotations;

namespace DebateLeague.Application.DTOs.DebateRound;

public class DebateRoundUpdateDto
{
    [StringLength(300)]
    public string? Topic { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public DebateStatus Status { get; set; }
}