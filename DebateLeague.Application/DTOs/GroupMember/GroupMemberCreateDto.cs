namespace DebateLeague.Application.DTOs.GroupMember;

public class GroupMemberCreateDto
{
    public int GroupId { get; set; }
    public string UserId { get; set; } = string.Empty;
}