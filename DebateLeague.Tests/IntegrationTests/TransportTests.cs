using System.Net;
using DebateLeague.Tests.IntegrationTests.Infrastructure;

namespace DebateLeague.Tests.IntegrationTests;

/// <summary>Phase 4: health endpoints, security headers and configured CORS origins.</summary>
public class TransportTests : IClassFixture<DebateLeagueApiFactory>
{
    private readonly ApiDriver _api;

    public TransportTests(DebateLeagueApiFactory factory) => _api = new ApiDriver(factory);

    [Theory]
    [InlineData("/health/live")]
    [InlineData("/health/ready")]
    public async Task HealthEndpoints_AreAnonymousAndHealthy(string path)
    {
        var response = await _api.AnonymousClient().GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Responses_CarrySecurityHeaders()
    {
        var response = await _api.AnonymousClient().GetAsync("/api/Auth/me");

        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
        Assert.Equal("no-referrer", response.Headers.GetValues("Referrer-Policy").Single());
        Assert.Contains("default-src 'none'", response.Headers.GetValues("Content-Security-Policy").Single());
    }

    [Fact]
    public async Task Cors_AllowsTheConfiguredOrigin_AndNoOtherOrigin()
    {
        async Task<HttpResponseMessage> PreflightAsync(string origin)
        {
            var request = new HttpRequestMessage(HttpMethod.Options, "/api/Auth/login");
            request.Headers.Add("Origin", origin);
            request.Headers.Add("Access-Control-Request-Method", "POST");
            return await _api.AnonymousClient().SendAsync(request);
        }

        var allowed = await PreflightAsync("http://localhost:3000");
        var other = await PreflightAsync("https://evil.example.com");

        Assert.Equal("http://localhost:3000", allowed.Headers.GetValues("Access-Control-Allow-Origin").Single());
        Assert.Equal("true", allowed.Headers.GetValues("Access-Control-Allow-Credentials").Single());
        Assert.False(other.Headers.Contains("Access-Control-Allow-Origin"));
    }
}
