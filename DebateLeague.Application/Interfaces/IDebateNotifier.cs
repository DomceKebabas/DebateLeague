using DebateLeague.Application.DTOs.Message;

namespace DebateLeague.Application.Interfaces;

/// <summary>
/// Pushes real-time events to connected clients. Implemented with SignalR in the API layer,
/// so Application never depends on SignalR. Event names and payloads are part of the public
/// contract with the frontend: don't change them without asking.
/// </summary>
public interface IDebateNotifier
{
    /// <summary>SignalR event "DebateEvaluated"(debateId) to the debate's group.</summary>
    Task DebateEvaluatedAsync(int groupId, int debateId);

    /// <summary>SignalR event "ReceiveMessage"(message) to the message's group.</summary>
    Task MessageCreatedAsync(int groupId, MessageReadDto message);
}
