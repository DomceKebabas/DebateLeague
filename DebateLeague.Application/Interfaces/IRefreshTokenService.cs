using DebateLeague.Application.DTOs.User;

namespace DebateLeague.Application.Interfaces;

/// <summary>The outcome of a successful refresh: a new access token and a new (rotated) refresh token.</summary>
public record RefreshResult(UserReadDto User, string AccessToken, string RefreshToken);

/// <summary>
/// Refresh tokens (decision D9): a short-lived access token is renewed with a long-lived,
/// single-use refresh token. Raw tokens are only ever returned here; the database stores hashes.
/// </summary>
public interface IRefreshTokenService
{
    /// <summary>Starts a session: returns a new raw refresh token for the user.</summary>
    Task<string> IssueAsync(string userId);

    /// <summary>
    /// Exchanges a valid refresh token that belongs to <paramref name="userId"/> for a new access
    /// token and a new refresh token. Returns null if the token is unknown, expired, or someone
    /// else's. Presenting an already-used token long after its use is treated as theft and ends
    /// all of the user's sessions.
    /// </summary>
    Task<RefreshResult?> RotateAsync(string userId, string rawToken);

    /// <summary>Ends the session that this token belongs to (logout).</summary>
    Task RevokeAsync(string userId, string rawToken);
}
