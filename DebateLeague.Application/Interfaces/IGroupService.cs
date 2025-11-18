using DebateLeague.Application.DTOs.Group;
using DebateLeague.Application.DTOs.GroupMember;

namespace DebateLeague.Application.Interfaces;

public interface IGroupService
{
    Task<List<GroupReadDto>> GetAllGroupsAsync(string? userId = null);
    Task<GroupReadDto?> GetGroupByIdAsync(int id, string? userId = null);
    Task<GroupReadDto?> CreateGroupAsync(GroupCreateDto dto);
    Task<GroupReadDto?> UpdateGroupAsync(int id, GroupUpdateDto dto, string? userId = null);
    Task<bool> DeleteGroupAsync(int id, string? userId = null);
    Task<bool> JoinGroupAsync(int groupId, string userId);
    Task<bool> LeaveGroupAsync(int groupId, string userId);
    Task<List<GroupMemberReadDto>> GetGroupMembersAsync(int groupId);
    Task<bool> RemoveMemberAsync(int groupId, string userId, string requesterId);
}