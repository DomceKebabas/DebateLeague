using DebateLeague.Domain.Enums;

namespace DebateLeague.Application.DTOs.DebateRound;

public class DebateRoundReadDto
{
    public int Id { get; set; }
    public string Topic { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public DebateStatus Status { get; set; }
    public string GroupName { get; set; } = string.Empty;
    public int GroupId { get; set; }
    
}