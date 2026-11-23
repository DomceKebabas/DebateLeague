using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DebateLeague.Tests.IntegrationTests.Infrastructure;

namespace DebateLeague.Tests.IntegrationTests;

/// <summary>Phase 4 (D11): input DTOs are validated with DataAnnotations and bad input is a 400.</summary>
public class ValidationTests : IClassFixture<DebateLeagueApiFactory>
{
    private readonly ApiDriver _api;

    public ValidationTests(DebateLeagueApiFactory factory) => _api = new ApiDriver(factory);

    // Formerly KnownBugTests.Register_WithEmptyCredentials_Returns400 (fixed in Phase 4).
    [Fact]
    public async Task Register_WithEmptyCredentials_Returns400()
    {
        var response = await _api.AnonymousClient().PostAsJsonAsync("/api/Auth/register",
            new { username = "", email = "", password = "" }, ApiDriver.Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("ab", "a@example.com", "Correct-Horse-1")]          // username too short
    [InlineData("valid_name", "not-an-email", "Correct-Horse-1")]   // bad email
    [InlineData("valid_name", "a@example.com", "short")]            // password too short
    public async Task Register_WithInvalidFields_Returns400_WithAMessage(string username, string email, string password)
    {
        var response = await _api.AnonymousClient().PostAsJsonAsync("/api/Auth/register",
            new { username, email, password }, ApiDriver.Json);
        var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.False(string.IsNullOrWhiteSpace(body.GetProperty("message").GetString()));
        Assert.True(body.TryGetProperty("errors", out _));
    }

    [Fact]
    public async Task CreateDebate_WithAnEmptyTopic_OrBadGroupId_Returns400()
    {
        var owner = await _api.RegisterAsync("owner");
        var group = await _api.CreateGroupAsync(owner);

        var emptyTopic = await owner.Client.PostAsJsonAsync("/api/Debate", new
        {
            topic = "", startDate = DateTime.UtcNow, endDate = DateTime.UtcNow.AddHours(1), groupId = group.Id
        }, ApiDriver.Json);
        var notANumber = await owner.Client.PostAsJsonAsync("/api/Debate", new
        {
            topic = "t", startDate = DateTime.UtcNow, endDate = DateTime.UtcNow.AddHours(1), groupId = "abc"
        }, ApiDriver.Json);

        Assert.Equal(HttpStatusCode.BadRequest, emptyTopic.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, notANumber.StatusCode);
    }

    [Fact]
    public async Task CreateDebate_AcceptsTheGroupIdAsANumberOrAsAString()
    {
        var owner = await _api.RegisterAsync("owner");
        var group = await _api.CreateGroupAsync(owner);
        object Body(object groupId) => new
        {
            topic = "t", startDate = DateTime.UtcNow, endDate = DateTime.UtcNow.AddHours(1), groupId
        };

        var asNumber = await owner.Client.PostAsJsonAsync("/api/Debate", Body(group.Id), ApiDriver.Json);
        var asString = await owner.Client.PostAsJsonAsync("/api/Debate", Body(group.Id.ToString()), ApiDriver.Json);

        Assert.Equal(HttpStatusCode.Created, asNumber.StatusCode);
        Assert.Equal(HttpStatusCode.Created, asString.StatusCode);
    }

    [Fact]
    public async Task Argument_WithEmptyContent_Returns400()
    {
        var (pro, _, debate) = await _api.SetUpTwoPlayerDebateAsync();

        var response = await _api.SubmitArgumentAsync(pro, debate.Id, "", isPro: true);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Message_WithEmptyContent_Returns400()
    {
        var owner = await _api.RegisterAsync("owner");
        var group = await _api.CreateGroupAsync(owner);

        var response = await owner.Client.PostAsJsonAsync("/api/Message", new { groupId = group.Id, content = "" }, ApiDriver.Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
