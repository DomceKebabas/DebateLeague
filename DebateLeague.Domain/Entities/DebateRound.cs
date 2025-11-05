using DebateLeague.Domain.Enums;

namespace DebateLeague.Domain.Entities;

public class DebateRound
{
    public int Id { get; set; }
    public string Topic { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public DebateStatus Status { get; set; }
    public int GroupId { get; set; }
    public string Result { get; set; } = string.Empty;
    public string? WinnerId { get; set; }
    
    public Group Group { get; set; } =  null!;
    public User? Winner { get; set; }
}