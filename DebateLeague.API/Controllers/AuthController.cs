using DebateLeague.API.Contracts;
using System.ComponentModel.DataAnnotations;
using DebateLeague.Application.DTOs;
using DebateLeague.Application.DTOs.User;
using DebateLeague.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace DebateLeague.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[EnableRateLimiting("auth")]
public class AuthController : ControllerBase
{
    private const string RefreshCookiePrefix = "dl_rt_";

    private readonly IAuthService _authService;
    private readonly IRefreshTokenService _refreshTokens;
    private readonly ICurrentUser _currentUser;

    public AuthController(IAuthService authService, IRefreshTokenService refreshTokens, ICurrentUser currentUser)
    {
        _currentUser = currentUser;
        _refreshTokens = refreshTokens;
        _authService = authService;
    }

    [HttpPost("register")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Register([FromBody] UserCreateDto dto)
    {
        var (user, token) = await _authService.RegisterAsync(dto);

        if (user == null)
            return BadRequest(new { message = "User with this email or username already exists" });

        await StartSessionAsync(user.Id);
        return Ok(new AuthResponse(user, token!));
    }

    [HttpPost("login")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Login([FromBody] LoginDto dto)
    {
        var (user, token) = await _authService.LoginAsync(dto.Email, dto.Password);

        if (user == null)
            return Unauthorized(new { message = "Invalid email or password" });

        await StartSessionAsync(user.Id);
        return Ok(new { user, token });
    }

    /// <summary>
    /// Renews the access token from the user's refresh cookie (decision D9). The client names the
    /// user because each user has their own cookie, so several accounts can be signed in at once
    /// in one browser (one per tab).
    /// </summary>
    [HttpPost("refresh")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Refresh([FromBody] RefreshRequest request)
    {
        var cookieName = RefreshCookiePrefix + request.UserId;
        if (!Request.Cookies.TryGetValue(cookieName, out var raw) || string.IsNullOrEmpty(raw))
            return Unauthorized(new { message = "No active session" });

        var result = await _refreshTokens.RotateAsync(request.UserId, raw);
        if (result == null)
        {
            Response.Cookies.Delete(cookieName, CookieOptions(expires: null));
            return Unauthorized(new { message = "Session expired. Please sign in again." });
        }

        SetRefreshCookie(request.UserId, result.RefreshToken);
        return Ok(new AuthResponse(result.User, result.AccessToken));
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout([FromBody] RefreshRequest request)
    {
        var cookieName = RefreshCookiePrefix + request.UserId;
        if (Request.Cookies.TryGetValue(cookieName, out var raw) && !string.IsNullOrEmpty(raw))
            await _refreshTokens.RevokeAsync(request.UserId, raw);

        Response.Cookies.Delete(cookieName, CookieOptions(expires: null));
        return NoContent();
    }

    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType<UserReadDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCurrentUser()
    {
        var userId = _currentUser.UserId;

        if (string.IsNullOrEmpty(userId))
            return Unauthorized(new { message = "Invalid token" });

        var user = await _authService.GetCurrentUserAsync(userId);

        if (user == null)
            return NotFound(new { message = "User not found" });

        return Ok(user);
    }

    private async Task StartSessionAsync(string userId)
    {
        var raw = await _refreshTokens.IssueAsync(userId);
        SetRefreshCookie(userId, raw);
    }

    private void SetRefreshCookie(string userId, string raw) =>
        Response.Cookies.Append(RefreshCookiePrefix + userId, raw,
            CookieOptions(DateTimeOffset.UtcNow.Add(Application.Services.RefreshTokenService.Lifetime)));

    /// <summary>HttpOnly (scripts cannot read it) and limited to the auth endpoints.</summary>
    private CookieOptions CookieOptions(DateTimeOffset? expires) => new()
    {
        HttpOnly = true,
        Secure = Request.IsHttps,
        // Over HTTPS the SPA may be hosted on another site than the API; locally Lax is enough.
        SameSite = Request.IsHttps ? SameSiteMode.None : SameSiteMode.Lax,
        Path = "/api/Auth",
        Expires = expires
    };
}

public class RefreshRequest
{
    [Required, StringLength(64)]
    public string UserId { get; set; } = string.Empty;
}
