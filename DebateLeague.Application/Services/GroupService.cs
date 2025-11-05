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

    public Task<GroupReadDto?> GetGroupByIdAsync(int id)
    {
        throw new NotImplementedException();
    }

    public Task<List<GroupReadDto>> GetGroupsByIdAsync(int id)
    {
        throw new NotImplementedException();
    }

    public async Task<GroupReadDto>? CreateGroupAsync(GroupCreateDto dto)
    {
        var owner = await _context.Users.FindAsync(dto.OwnerId);
        if (owner == null)
        {
            return null;
        }

        var group = new Group
        {
            Name = dto.Name,
            OwnerId = dto.OwnerId,
        };
        
        _context.Add(group);
        await _context.SaveChangesAsync();
        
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

    public Task<GroupReadDto?> UpdateGroupAsync(int id, GroupUpdateDto dto)
    {
        throw new NotImplementedException();
    }

    public Task<bool> DeleteGroupAsync(int id)
    {
        throw new NotImplementedException();
    }

    public Task<bool> JoinGroupAsync(int groupId, string userId)
    {
        throw new NotImplementedException();
    }

    public Task<bool> LeaveGroupAsync(int groupId, string userId)
    {
        throw new NotImplementedException();
    }

    public Task<List<GroupMemberReadDto>> GetGroupMembersAsync(int groupId)
    {
        throw new NotImplementedException();
    }

    public Task<bool> RemoveMemberAsync(int groupId, string userId, string requesterId)
    {
        throw new NotImplementedException();
    }
}