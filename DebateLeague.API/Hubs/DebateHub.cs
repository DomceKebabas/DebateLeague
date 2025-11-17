using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace DebateLeague.API.Hubs;

[Authorize]
public class DebateHub : Hub
{
    public override async Task OnConnectedAsync()
    {
        // Connection established - no need to broadcast to all clients
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        // Connection closed - no need to broadcast to all clients
        await base.OnDisconnectedAsync(exception);
    }

    // Join a specific debate room
    public async Task JoinDebate(int debateId)
    {
        var debateRoomKey = $"debate_{debateId}";
        await Groups.AddToGroupAsync(Context.ConnectionId, debateRoomKey);
    }

    // Leave a specific debate room
    public async Task LeaveDebate(int debateId)
    {
        var debateRoomKey = $"debate_{debateId}";
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, debateRoomKey);
    }

    // Join a specific group (debate room)
    public async Task JoinGroup(int groupId)
    {
        var userName = Context.User?.FindFirstValue(ClaimTypes.Name) ?? "Unknown";
        await Groups.AddToGroupAsync(Context.ConnectionId, groupId.ToString());
        await Clients.Group(groupId.ToString())
            .SendAsync("UserJoinedGroup", userName, groupId);
    }

    // Leave a specific group
    public async Task LeaveGroup(int groupId)
    {
        var userName = Context.User?.FindFirstValue(ClaimTypes.Name) ?? "Unknown";
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupId.ToString());
        await Clients.Group(groupId.ToString())
            .SendAsync("UserLeftGroup", userName, groupId);
    }

    // Send message to a specific group
    public async Task SendMessageToGroup(int groupId, string message)
    {
        var userName = Context.User?.FindFirstValue(ClaimTypes.Name) ?? "Unknown";
        var userId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        
        await Clients.Group(groupId.ToString())
            .SendAsync("ReceiveMessage", new
            {
                Username = userName,
                UserId = userId,
                Content = message,
                Timestamp = DateTime.UtcNow,
                GroupId = groupId
            });
    }

    // Notify group about new argument
    public async Task NotifyNewArgument(int groupId, int debateId, object argument)
    {
        await Clients.Group(groupId.ToString())
            .SendAsync("NewArgument", debateId, argument);
    }

    // Notify group about new vote
    public async Task NotifyNewVote(int groupId, int debateId, bool isPro)
    {
        var userName = Context.User?.FindFirstValue(ClaimTypes.Name) ?? "Unknown";
        await Clients.Group(groupId.ToString())
            .SendAsync("NewVote", debateId, userName, isPro);
    }

    // Notify typing indicator
    public async Task NotifyTyping(int groupId, bool isTyping)
    {
        var userName = Context.User?.FindFirstValue(ClaimTypes.Name) ?? "Unknown";
        await Clients.OthersInGroup(groupId.ToString())
            .SendAsync("UserTyping", userName, isTyping);
    }

    // Broadcast debate results
    public async Task BroadcastDebateResults(int groupId, int debateId, object results)
    {
        await Clients.Group(groupId.ToString())
            .SendAsync("DebateResults", debateId, results);
    }
}