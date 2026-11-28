using DebateLeague.Application.DTOs.User;

namespace DebateLeague.API.Contracts;

// Named response shapes for endpoints that used to return anonymous objects. The JSON is unchanged
// (camelCase property names); naming them lets OpenAPI describe the responses, so the frontend's
// types can be generated from them.
public record MessageResponse(string Message);
public record AuthResponse(UserReadDto User, string Token);
public record IsMyTurnResponse(bool IsYourTurn);
public record CanCreateTeamsResponse(bool CanCreate, string Message);
public record RankResponse(int Rank);
public record EvaluationQueuedResponse(string Message, int DebateId);
