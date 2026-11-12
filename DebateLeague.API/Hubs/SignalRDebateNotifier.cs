using DebateLeague.Application.DTOs.Message;
using DebateLeague.Application.Interfaces;
using Microsoft.AspNetCore.SignalR;

namespace DebateLeague.API.Hubs;

/// <summary>
/// SignalR implementation of the Application's IDebateNotifier port. Clients join groups named
/// by groupId (DebateHub.JoinGroup). Event names and payloads are the frontend contract.
/// </summary>
public class SignalRDebateNotifier : IDebateNotifier
{
    private readonly IHubContext<DebateHub> _hubContext;

    public SignalRDebateNotifier(IHubContext<DebateHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public Task DebateEvaluatedAsync(int groupId, int debateId) =>
        _hubContext.Clients.Group(groupId.ToString()).SendAsync("DebateEvaluated", debateId);

    public Task MessageCreatedAsync(int groupId, MessageReadDto message) =>
        _hubContext.Clients.Group(groupId.ToString()).SendAsync("ReceiveMessage", message);
}
