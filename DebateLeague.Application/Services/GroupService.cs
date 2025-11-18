using DebateLeague.Application.Data;
using DebateLeague.Application.DTOs.Group;
using DebateLeague.Application.DTOs.GroupMember;
using DebateLeague.Application.Interfaces;
using DebateLeague.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DebateLeague.Application.Services;

public class GroupService : IGroupService
{
    private readonly DebateDbContext _context;

    public GroupService(DebateDbContext context)
    {
        _context = context;
    }

    public async Task<List<GroupReadDto>> GetAllGroupsAsync()
    {
        var groups = await _context.Groups
            .Include(g => g.Owner)
            .Include(g => g.GroupMembers)
            .ToListAsync();

        return groups.Select(g => new GroupReadDto
        {
            Id = g.Id,
            Name = g.Name,
            OwnerId = g.OwnerId,
            OwnerName = g.Owner.Username,
            MemberCount = g.GroupMembers.Count,
            CreatedAt = g.CreatedAt
        }).ToList();
    }

    public async Task<List<GroupReadDto>> GetUserGroupsAsync(string userId)
    {
        var groups = await _context.Groups
            .Include(g => g.Owner)
            .Include(g => g.GroupMembers)
            .Where(g => g.GroupMembers.Any(gm => gm.UserId == userId))
            .ToListAsync();

        return groups.Select(g => new GroupReadDto
        {
            Id = g.Id,
            Name = g.Name,
            OwnerId = g.OwnerId,
            OwnerName = g.Owner.Username,
            MemberCount = g.GroupMembers.Count,
            CreatedAt = g.CreatedAt
        }).ToList();
    }

    public async Task<GroupReadDto?> GetGroupByIdAsync(int id)
    {
        var group = await _context.Groups
            .Include(g => g.Owner)
            .Include(g => g.GroupMembers)
            .FirstOrDefaultAsync(g => g.Id == id);

        if (group == null)
            return null;

        return new GroupReadDto
        {
            Id = group.Id,
            Name = group.Name,
            OwnerId = group.OwnerId,
            OwnerName = group.Owner.Username,
            MemberCount = group.GroupMembers.Count,
            CreatedAt = group.CreatedAt
        };
    }

    public async Task<GroupReadDto?> CreateGroupAsync(GroupCreateDto dto)
    {
        var owner = await _context.Users.FindAsync(dto.OwnerId);
        if (owner == null)
            return null;

        var group = new Group
        {
            Name = dto.Name,
            OwnerId = dto.OwnerId,
            CreatedAt = DateTime.UtcNow
        };
    
        _context.Groups.Add(group);
        await _context.SaveChangesAsync();
    
        // PATAISYTA: Pridėti owner kaip member su teisingu laiku
        var membership = new GroupMember
        {
            GroupId = group.Id,
            UserId = dto.OwnerId,
            JoinedAt = DateTime.UtcNow
        };
        _context.GroupMembers.Add(membership);
        await _context.SaveChangesAsync();

        return new GroupReadDto
        {
            Id = group.Id,
            Name = group.Name,
            OwnerId = group.OwnerId,
            OwnerName = owner.Username,
            MemberCount = 1,
            CreatedAt = group.CreatedAt
        };
    }

    public async Task<GroupReadDto?> UpdateGroupAsync(int id, GroupUpdateDto dto, string? userId = null)
    {
        var group = await _context.Groups
            .Include(g => g.Owner)
            .Include(g => g.GroupMembers)
            .FirstOrDefaultAsync(g => g.Id == id);

        if (group == null)
            return null;

        // Authorization: Only the owner can update the group
        if (userId != null && group.OwnerId != userId)
            return null;

        if (!string.IsNullOrEmpty(dto.Name))
            group.Name = dto.Name;

        await _context.SaveChangesAsync();

        return new GroupReadDto
        {
            Id = group.Id,
            Name = group.Name,
            OwnerId = group.OwnerId,
            OwnerName = group.Owner.Username,
            MemberCount = group.GroupMembers.Count,
            CreatedAt = group.CreatedAt
        };
    }

    public async Task<bool> DeleteGroupAsync(int id, string? userId = null)
    {
        var group = await _context.Groups.FindAsync(id);

        if (group == null)
            return false;

        // Authorization: Only the owner can delete the group
        if (userId != null && group.OwnerId != userId)
            return false;

        _context.Groups.Remove(group);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> JoinGroupAsync(int groupId, string userId)
    {
        var group = await _context.Groups.FindAsync(groupId);
        if (group == null)
            return false;

        var existingMembership = await _context.GroupMembers
            .FirstOrDefaultAsync(gm => gm.GroupId == groupId && gm.UserId == userId);

        if (existingMembership != null)
            return false; // Already a member

        var membership = new GroupMember
        {
            GroupId = groupId,
            UserId = userId,
            JoinedAt = DateTime.UtcNow
        };

        _context.GroupMembers.Add(membership);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> LeaveGroupAsync(int groupId, string userId)
    {
        var group = await _context.Groups.FindAsync(groupId);
        if (group == null)
            return false;

        // Owner cannot leave their own group
        if (group.OwnerId == userId)
            return false;

        var membership = await _context.GroupMembers
            .FirstOrDefaultAsync(gm => gm.GroupId == groupId && gm.UserId == userId);

        if (membership == null)
            return false;

        _context.GroupMembers.Remove(membership);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<List<GroupMemberReadDto>> GetGroupMembersAsync(int groupId)
    {
        var members = await _context.GroupMembers
            .Include(gm => gm.User)
            .Include(gm => gm.Group)
            .Where(gm => gm.GroupId == groupId)
            .ToListAsync();

        return members.Select(gm => new GroupMemberReadDto
        {
            GroupId = gm.GroupId,
            GroupName = gm.Group.Name,
            UserId = gm.UserId,
            Username = gm.User.Username,
            JoinedAt = gm.JoinedAt
        }).ToList();
    }

    public async Task<bool> RemoveMemberAsync(int groupId, string userId, string requesterId)
    {
        var group = await _context.Groups.FindAsync(groupId);
        if (group == null)
            return false;

        // Only owner can remove members
        if (group.OwnerId != requesterId)
            return false;

        // Owner cannot remove themselves
        if (userId == group.OwnerId)
            return false;

        var membership = await _context.GroupMembers
            .FirstOrDefaultAsync(gm => gm.GroupId == groupId && gm.UserId == userId);

        if (membership == null)
            return false;

        _context.GroupMembers.Remove(membership);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> InviteMemberAsync(int groupId, string userEmail, string requesterId)
    {
        var group = await _context.Groups.FindAsync(groupId);
        if (group == null)
            return false;

        // Only owner can invite members
        if (group.OwnerId != requesterId)
            return false;

        // Find user by email
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == userEmail);
        if (user == null)
            return false;

        // Check if user is already a member
        var existingMembership = await _context.GroupMembers
            .FirstOrDefaultAsync(gm => gm.GroupId == groupId && gm.UserId == user.Id);

        if (existingMembership != null)
            return false; // Already a member

        // Add user to group
        var membership = new GroupMember
        {
            GroupId = groupId,
            UserId = user.Id,
            JoinedAt = DateTime.UtcNow
        };

        _context.GroupMembers.Add(membership);
        await _context.SaveChangesAsync();
        return true;
    }
}