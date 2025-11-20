using DebateLeague.API.Hubs;
using DebateLeague.Application.Services;
using Microsoft.AspNetCore.SignalR;

namespace DebateLeague.API.Services;

public class DebateHubContextAdapter : IDebateHubContext
{
    private readonly IHubContext<DebateHub> _hubContext;

    public DebateHubContextAdapter(IHubContext<DebateHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public async Task BroadcastDebateEvaluated(int groupId, int debateId)
    {
        await _hubContext.Clients.Group(groupId.ToString())
            .SendAsync("DebateEvaluated", debateId);
    }
}