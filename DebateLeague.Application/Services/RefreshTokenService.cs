using System.Security.Cryptography;
using System.Text;
using DebateLeague.Application.DTOs.User;
using DebateLeague.Application.Interfaces;
using DebateLeague.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DebateLeague.Application.Services;

public class RefreshTokenService : IRefreshTokenService
{
    /// <summary>How long a session survives without being used.</summary>
    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(14);

    /// <summary>
    /// Two tabs of one browser can refresh at the same moment, so a token that was used only
    /// a few seconds ago is still accepted. Reuse after this window means a stolen token.
    /// </summary>
    private static readonly TimeSpan ReuseGrace = TimeSpan.FromSeconds(30);

    private readonly IAppDbContext _db;
    private readonly ITokenService _tokens;
    private readonly TimeProvider _time;

    public RefreshTokenService(IAppDbContext db, ITokenService tokens, TimeProvider time)
    {
        _db = db;
        _tokens = tokens;
        _time = time;
    }

    private DateTime Now => _time.GetUtcNow().UtcDateTime;

    public async Task<string> IssueAsync(string userId)
    {
        var raw = Base64Url(RandomNumberGenerator.GetBytes(32));
        _db.RefreshTokens.Add(new RefreshToken
        {
            UserId = userId,
            TokenHash = Hash(raw),
            CreatedAt = Now,
            ExpiresAt = Now + Lifetime
        });
        await _db.SaveChangesAsync();
        return raw;
    }

    public async Task<RefreshResult?> RotateAsync(string userId, string rawToken)
    {
        var hash = Hash(rawToken);
        var token = await _db.RefreshTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == hash && t.UserId == userId);

        if (token == null || token.ExpiresAt <= Now)
            return null;

        if (token.RevokedAt != null)
        {
            // Only a token that was exchanged a moment ago is tolerated (two tabs racing);
            // logout and theft revocations are final.
            if (!token.WasRotated)
                return null;

            if (Now - token.RevokedAt.Value > ReuseGrace)
            {
                // A used token came back long after its use: assume it was stolen and end every
                // session of this user.
                var now = Now;
                await _db.RefreshTokens
                    .Where(t => t.UserId == userId && t.RevokedAt == null)
                    .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now));
                return null;
            }
            // Used a moment ago: accept it and hand out a fresh token.
        }
        else
        {
            token.RevokedAt = Now;
            token.WasRotated = true;
        }

        var next = await IssueAsync(userId); // also saves the revocation above

        var user = token.User;
        return new RefreshResult(
            new UserReadDto { Id = user.Id, Email = user.Email, Username = user.Username },
            _tokens.CreateToken(user),
            next);
    }

    public async Task RevokeAsync(string userId, string rawToken)
    {
        var hash = Hash(rawToken);
        await _db.RefreshTokens
            .Where(t => t.TokenHash == hash && t.UserId == userId && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, Now));
    }

    private static string Hash(string raw) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(raw)));

    private static string Base64Url(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
