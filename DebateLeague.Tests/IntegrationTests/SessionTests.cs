using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using DebateLeague.Tests.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;

namespace DebateLeague.Tests.IntegrationTests;

/// <summary>
/// Phase 4 (D9): short-lived access tokens, a rotating refresh token in an httpOnly cookie,
/// case-insensitive emails and a rate limit on the auth endpoints.
/// </summary>
public class SessionTests : IClassFixture<DebateLeagueApiFactory>
{
    private readonly DebateLeagueApiFactory _factory;

    public SessionTests(DebateLeagueApiFactory factory) => _factory = factory;

    // Cookies are handled by hand so each test controls exactly which refresh token is presented.
    private HttpClient NewClient(DebateLeagueApiFactory? factory = null) =>
        (factory ?? _factory).CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

    private record Session(string UserId, string Email, string Password, string AccessToken, string RefreshCookie);

    private static string CookieName(string userId) => "dl_rt_" + userId;

    private static string? ReadRefreshCookie(HttpResponseMessage response, string userId)
    {
        if (!response.Headers.TryGetValues("Set-Cookie", out var cookies)) return null;
        var line = cookies.FirstOrDefault(c => c.StartsWith(CookieName(userId) + "="));
        return line?.Split(';')[0][(CookieName(userId).Length + 1)..];
    }

    private async Task<Session> RegisterAsync(string? email = null)
    {
        var name = ApiDriver.Unique("user");
        email ??= name + "@example.com";
        const string password = "Correct-Horse-1";
        var response = await NewClient().PostAsJsonAsync("/api/Auth/register",
            new { username = name, email, password }, ApiDriver.Json);
        var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var userId = body.GetProperty("user").GetProperty("id").GetString()!;
        return new Session(userId, email, password, body.GetProperty("token").GetString()!,
            ReadRefreshCookie(response, userId)!);
    }

    private Task<HttpResponseMessage> RefreshAsync(string userId, string? cookieValue, HttpClient? client = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/Auth/refresh")
        {
            Content = JsonContent.Create(new { userId }, options: ApiDriver.Json)
        };
        if (cookieValue != null)
            request.Headers.Add("Cookie", $"{CookieName(userId)}={cookieValue}");
        return (client ?? NewClient()).SendAsync(request);
    }

    [Fact]
    public async Task Login_SetsAnHttpOnlyRefreshCookie()
    {
        var session = await RegisterAsync();

        var response = await NewClient().PostAsJsonAsync("/api/Auth/login",
            new { email = session.Email, password = session.Password }, ApiDriver.Json);

        var setCookie = response.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith(CookieName(session.UserId)));
        Assert.Contains("httponly", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("path=/api/Auth", setCookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AccessToken_LastsAboutAnHour()
    {
        var session = await RegisterAsync();

        var lifetime = new JwtSecurityTokenHandler().ReadJwtToken(session.AccessToken).ValidTo - DateTime.UtcNow;

        Assert.InRange(lifetime.TotalMinutes, 58, 61);
    }

    [Fact]
    public async Task Refresh_ReturnsAWorkingAccessToken_AndRotatesTheCookie()
    {
        var session = await RegisterAsync();

        var response = await RefreshAsync(session.UserId, session.RefreshCookie);
        var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        var newCookie = ReadRefreshCookie(response, session.UserId);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(newCookie);
        Assert.NotEqual(session.RefreshCookie, newCookie);
        var client = NewClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.GetProperty("token").GetString());
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/Auth/me")).StatusCode);
    }

    [Fact]
    public async Task Refresh_WithoutACookie_Returns401()
    {
        var session = await RegisterAsync();

        var response = await RefreshAsync(session.UserId, cookieValue: null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Refresh_WithAnotherUsersToken_Returns401()
    {
        var alice = await RegisterAsync();
        var bob = await RegisterAsync();

        // Bob's token presented under Alice's id (the cookie name is per user).
        var response = await RefreshAsync(alice.UserId, bob.RefreshCookie);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ReusingAnOldRefreshToken_LaterOn_EndsEverySession()
    {
        var session = await RegisterAsync();
        var first = await RefreshAsync(session.UserId, session.RefreshCookie);
        var secondCookie = ReadRefreshCookie(first, session.UserId)!;

        // Time passes: the first token was used a while ago.
        await _factory.QueryDbAsync(db => db.RefreshTokens
            .Where(t => t.UserId == session.UserId && t.RevokedAt != null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, DateTime.UtcNow.AddMinutes(-5))));
        var replay = await RefreshAsync(session.UserId, session.RefreshCookie);
        var legitimate = await RefreshAsync(session.UserId, secondCookie);

        Assert.Equal(HttpStatusCode.Unauthorized, replay.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, legitimate.StatusCode); // the theft ended the session
    }

    [Fact]
    public async Task ReusingATokenRightAway_IsAccepted_BecauseTwoTabsCanRaceEachOther()
    {
        var session = await RegisterAsync();
        await RefreshAsync(session.UserId, session.RefreshCookie);

        var second = await RefreshAsync(session.UserId, session.RefreshCookie);

        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
    }

    [Fact]
    public async Task Logout_EndsTheSession()
    {
        var session = await RegisterAsync();
        var logout = new HttpRequestMessage(HttpMethod.Post, "/api/Auth/logout")
        {
            Content = JsonContent.Create(new { userId = session.UserId }, options: ApiDriver.Json)
        };
        logout.Headers.Add("Cookie", $"{CookieName(session.UserId)}={session.RefreshCookie}");

        Assert.Equal(HttpStatusCode.NoContent, (await NewClient().SendAsync(logout)).StatusCode);

        var refresh = await RefreshAsync(session.UserId, session.RefreshCookie);
        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
    }

    [Fact]
    public async Task Email_IsCaseInsensitive_ForLoginAndForDuplicates()
    {
        var name = ApiDriver.Unique("mixed");
        var email = $"{name}@Example.COM";
        await RegisterAsync(email);

        var login = await NewClient().PostAsJsonAsync("/api/Auth/login",
            new { email = email.ToLowerInvariant(), password = "Correct-Horse-1" }, ApiDriver.Json);
        var duplicate = await NewClient().PostAsJsonAsync("/api/Auth/register",
            new { username = ApiDriver.Unique("other"), email = email.ToUpperInvariant(), password = "Correct-Horse-1" }, ApiDriver.Json);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, duplicate.StatusCode);
    }

    [Fact]
    public async Task AuthEndpoints_AreRateLimited()
    {
        using var limited = new DebateLeagueApiFactory { AuthPermitPerMinute = "3" };
        var client = NewClient(limited);

        HttpResponseMessage last = null!;
        for (var i = 0; i < 4; i++)
            last = await client.PostAsJsonAsync("/api/Auth/login",
                new { email = "nobody@example.com", password = "wrong-password" }, ApiDriver.Json);
        var body = JsonDocument.Parse(await last.Content.ReadAsStringAsync()).RootElement;

        Assert.Equal(HttpStatusCode.TooManyRequests, last.StatusCode);
        Assert.False(string.IsNullOrWhiteSpace(body.GetProperty("message").GetString()));
    }
}
