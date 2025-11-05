namespace DebateLeague.Application.DTOs.GroupMember;

public class GroupMemberReadDto
{
    public int GroupId { get; set; }
    public string GroupName { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public DateTime JoinedAt { get; set; }
}