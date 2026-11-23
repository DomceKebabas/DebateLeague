namespace DebateLeague.Application.DTOs.Vote;

/// <summary>
/// Public view of a vote. Replaces returning the Vote entity, which serialized the voter's
/// User including PasswordHash and Email.
/// </summary>
public class VoteReadDto
{
    public int Id { get; set; }
    public int DebateRoundId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public bool IsPro { get; set; }
    public DateTime VotedAt { get; set; }
}
