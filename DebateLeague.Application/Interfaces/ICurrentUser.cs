namespace DebateLeague.Application.Interfaces;

/// <summary>
/// The authenticated caller of the current request. Implemented in the API from the JWT
/// claims, so controllers (and, from Phase 4, authorization rules) don't parse claims themselves.
/// </summary>
public interface ICurrentUser
{
    /// <summary>The user's ID (JWT NameIdentifier claim), or null when unauthenticated.</summary>
    string? UserId { get; }
}
