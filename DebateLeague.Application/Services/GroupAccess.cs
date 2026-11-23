using DebateLeague.Application.Interfaces;
using DebateLeague.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace DebateLeague.Application.Services;

/// <summary>
/// The "GroupMember" and "GroupOwner" rules in one place. A debate, its teams, turns, arguments
/// and messages all belong to a group, and only that group's members may see or change them.
/// </summary>
internal static class GroupAccess
{
    /// <summary>The caller must be a member of the group (the owner is a member too).</summary>
    public static async Task EnsureGroupMemberAsync(IAppDbContext db, int groupId, string? userId)
    {
        if (!await db.Groups.AnyAsync(g => g.Id == groupId))
            throw new NotFoundException("Group not found");

        var isMember = userId != null &&
            await db.GroupMembers.AnyAsync(m => m.GroupId == groupId && m.UserId == userId);
        if (!isMember)
            throw new ForbiddenException("You are not a member of this group.");
    }

    /// <summary>The caller must be a member of the group that owns the debate.</summary>
    public static async Task EnsureDebateMemberAsync(IAppDbContext db, int debateId, string? userId)
    {
        var groupId = await db.DebateRounds
            .Where(d => d.Id == debateId)
            .Select(d => (int?)d.GroupId)
            .FirstOrDefaultAsync();
        if (groupId == null)
            throw new NotFoundException("Debate not found");

        await EnsureGroupMemberAsync(db, groupId.Value, userId);
    }

    /// <summary>The caller must be the group's owner.</summary>
    public static async Task EnsureGroupOwnerAsync(IAppDbContext db, int groupId, string? userId)
    {
        var ownerId = await db.Groups
            .Where(g => g.Id == groupId)
            .Select(g => g.OwnerId)
            .FirstOrDefaultAsync();
        if (ownerId == null)
            throw new NotFoundException("Group not found");
        if (userId == null || ownerId != userId)
            throw new ForbiddenException("Only the group owner can do this.");
    }
}
