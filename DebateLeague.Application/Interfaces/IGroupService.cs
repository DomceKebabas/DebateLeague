using DebateLeague.Application.DTOs.Group;
using DebateLeague.Application.DTOs.GroupMember;

namespace DebateLeague.Application.Interfaces;

public interface IGroupService
{
    Task<List<GroupReadDto>> GetAllGroupsAsync();
    Task<GroupReadDto?> GetGroupByIdAsync(int id);
    Task<GroupReadDto?> CreateGroupAsync(GroupCreateDto dto);
    Task<GroupReadDto?> UpdateGroupAsync(int id, GroupUpdateDto dto);
    Task<bool> DeleteGroupAsync(int id);
    Task<bool> JoinGroupAsync(int groupId, string userId);
    Task<bool> LeaveGroupAsync(int groupId, string userId);
    Task<List<GroupMemberReadDto>> GetGroupMembersAsync(int groupId);
    Task<bool> RemoveMemberAsync(int groupId, string userId, string requesterId);
}