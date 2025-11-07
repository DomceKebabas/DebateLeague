using System.Security.Claims;
using Microsoft.AspNetCore.SignalR;

namespace DebateLeague.API.Hubs;

public class DebateHub : Hub
{
    public async Task SendMessageToGroup(int groupId, string message)
    {
        var userName = Context.User.FindFirstValue(ClaimTypes.Name) ?? "Unknown";
        await Clients.Group(groupId.ToString())
            .SendAsync("getMessage", userName, message);
    }
}