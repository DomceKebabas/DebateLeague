using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using DebateLeague.Application.DTOs.User;
using DebateLeague.Tests.IntegrationTests.Infrastructure;

namespace DebateLeague.Tests.IntegrationTests;

public class AuthTests : IClassFixture<DebateLeagueApiFactory>
{
    private readonly ApiDriver _api;

    public AuthTests(DebateLeagueApiFactory factory) => _api = new ApiDriver(factory);

    [Fact]
    public async Task Register_ReturnsToken_ThatAuthenticatesMe()
    {
        var user = await _api.RegisterAsync();

        var me = await user.Client.GetFromJsonAsync<UserReadDto>("/api/Auth/me", ApiDriver.Json);

        Assert.NotNull(me);
        Assert.Equal(user.Id, me!.Id);
        Assert.Equal(user.Username, me.Username);
    }

    [Fact]
    public async Task Login_WithCorrectPassword_ReturnsWorkingToken()
    {
        var user = await _api.RegisterAsync();

        var response = await _api.AnonymousClient().PostAsJsonAsync("/api/Auth/login",
            new { email = user.Email, password = user.Password }, ApiDriver.Json);

        await ApiDriver.EnsureSuccessAsync(response, "login");
        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>(ApiDriver.Json);
        Assert.Equal(user.Id, auth!.User.Id);
        Assert.False(string.IsNullOrWhiteSpace(auth.Token));
    }

    [Fact]
    public async Task Login_WithWrongPassword_Returns401()
    {
        var user = await _api.RegisterAsync();

        var response = await _api.AnonymousClient().PostAsJsonAsync("/api/Auth/login",
            new { email = user.Email, password = "wrong-password" }, ApiDriver.Json);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Register_WithExistingEmail_Returns400()
    {
        var user = await _api.RegisterAsync();

        var response = await _api.AnonymousClient().PostAsJsonAsync("/api/Auth/register",
            new { username = ApiDriver.Unique("other"), email = user.Email, password = "Correct-Horse-1" },
            ApiDriver.Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithoutToken_Returns401()
    {
        var response = await _api.AnonymousClient().GetAsync("/api/Auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithTamperedToken_Returns401()
    {
        var user = await _api.RegisterAsync();
        var token = user.Client.DefaultRequestHeaders.Authorization!.Parameter!;
        var client = _api.AnonymousClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token[..^4] + "AAAA");

        var response = await client.GetAsync("/api/Auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
