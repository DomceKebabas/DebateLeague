using System.Security.Claims;
using DebateLeague.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace DebateLeague.API.Hubs;

/// <summary>
/// Realtime channel. Clients may only join the rooms of groups (and debates) they belong to, and
/// may only speak in a group they have joined. Server-to-client pushes (DebateEvaluated,
/// ReceiveMessage from POST /Message, ...) go through <see cref="SignalRDebateNotifier"/>;
/// the old client-callable broadcast methods (NotifyNewArgument, NotifyNewVote,
/// BroadcastDebateResults) were removed in Phase 4 because any client could use them to push
/// fake results to a group.
/// </summary>
[Authorize]
public class DebateHub : Hub
{
    private readonly IAppDbContext _db;

    public DebateHub(IAppDbContext db)
    {
        _db = db;
    }

    private string? UserId => Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
    private string UserName => Context.User?.FindFirstValue(ClaimTypes.Name) ?? "Unknown";

    private async Task EnsureGroupMemberAsync(int groupId)
    {
        var userId = UserId;
        var isMember = userId != null &&
            await _db.GroupMembers.AnyAsync(m => m.GroupId == groupId && m.UserId == userId);
        if (!isMember)
            throw new HubException("You are not a member of this group.");
    }

    // Join a specific debate room
    public async Task JoinDebate(int debateId)
    {
        var groupId = await _db.DebateRounds
            .Where(d => d.Id == debateId)
            .Select(d => (int?)d.GroupId)
            .FirstOrDefaultAsync();
        if (groupId == null)
            throw new HubException("Debate not found.");
        await EnsureGroupMemberAsync(groupId.Value);

        await Groups.AddToGroupAsync(Context.ConnectionId, $"debate_{debateId}");
    }

    // Leave a specific debate room
    public async Task LeaveDebate(int debateId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"debate_{debateId}");
    }

    // Join a group's room
    public async Task JoinGroup(int groupId)
    {
        await EnsureGroupMemberAsync(groupId);

        await Groups.AddToGroupAsync(Context.ConnectionId, groupId.ToString());
        await Clients.Group(groupId.ToString())
            .SendAsync("UserJoinedGroup", UserName, groupId);
    }

    // Leave a group's room
    public async Task LeaveGroup(int groupId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupId.ToString());
        await Clients.Group(groupId.ToString())
            .SendAsync("UserLeftGroup", UserName, groupId);
    }

    // Send a chat message to a group the caller belongs to
    public async Task SendMessageToGroup(int groupId, string message)
    {
        await EnsureGroupMemberAsync(groupId);

        if (string.IsNullOrWhiteSpace(message) || message.Length > 1000)
            throw new HubException("Messages must be between 1 and 1000 characters.");

        await Clients.Group(groupId.ToString())
            .SendAsync("ReceiveMessage", new
            {
                Username = UserName,
                UserId = UserId ?? string.Empty,
                Content = message,
                Timestamp = DateTime.UtcNow,
                GroupId = groupId
            });
    }

    // Typing indicator for the other members of a group
    public async Task NotifyTyping(int groupId, bool isTyping)
    {
        await EnsureGroupMemberAsync(groupId);

        await Clients.OthersInGroup(groupId.ToString())
            .SendAsync("UserTyping", UserName, isTyping);
    }
}
