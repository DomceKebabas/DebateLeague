using System.Net;
using System.Text.Json;
using DebateLeague.Tests.IntegrationTests.Infrastructure;

namespace DebateLeague.Tests.IntegrationTests;

/// <summary>Phase 4 (D10): errors are RFC 7807 ProblemDetails with a message field kept for the frontend.</summary>
public class ErrorFormatTests : IClassFixture<DebateLeagueApiFactory>
{
    private readonly ApiDriver _api;

    public ErrorFormatTests(DebateLeagueApiFactory factory) => _api = new ApiDriver(factory);

    [Fact]
    public async Task DomainError_IsProblemDetails_WithMessage()
    {
        var owner = await _api.RegisterAsync("owner");

        var response = await owner.Client.PostAsync("/api/Team/debate/999999/create-teams", null);
        var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(404, body.GetProperty("status").GetInt32());
        Assert.Equal("Debate not found", body.GetProperty("message").GetString());
        Assert.True(body.TryGetProperty("traceId", out _));
    }

    [Fact]
    public async Task Unauthenticated_Request_GetsAProblemDetailsBody()
    {
        var response = await _api.AnonymousClient().GetAsync("/api/Auth/me");
        var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(401, body.GetProperty("status").GetInt32());
        Assert.True(body.TryGetProperty("message", out _));
    }
}
