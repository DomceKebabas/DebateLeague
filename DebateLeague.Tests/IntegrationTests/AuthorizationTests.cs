using System.Net;
using System.Net.Http.Json;
using DebateLeague.Application.DTOs.DebateRound;
using DebateLeague.Tests.IntegrationTests.Infrastructure;

namespace DebateLeague.Tests.IntegrationTests;

/// <summary>
/// Phase 4: everything that belongs to a group needs authentication, and then membership
/// (or ownership for the owner-only actions).
/// </summary>
public class AuthorizationTests : IClassFixture<DebateLeagueApiFactory>
{
    private readonly ApiDriver _api;

    public AuthorizationTests(DebateLeagueApiFactory factory) => _api = new ApiDriver(factory);

    // Formerly KnownBugTests.GroupMembers_RequiresAuthentication (fixed in Phase 4).
    [Fact]
    public async Task GroupMembers_RequiresAuthentication()
    {
        var owner = await _api.RegisterAsync("owner");
        var group = await _api.CreateGroupAsync(owner);

        var response = await _api.AnonymousClient().GetAsync($"/api/Group/{group.Id}/members");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // Formerly KnownBugTests.CreateDebate_InGroupTheUserDoesNotOwn_IsForbidden (fixed in Phase 4).
    [Fact]
    public async Task CreateDebate_InGroupTheUserDoesNotOwn_IsForbidden()
    {
        var owner = await _api.RegisterAsync("owner");
        var member = await _api.RegisterAsync("member");
        var group = await _api.CreateGroupAsync(owner, member);

        var response = await member.Client.PostAsJsonAsync("/api/Debate", new
        {
            topic = "Hijacked topic",
            startDate = DateTime.UtcNow,
            endDate = DateTime.UtcNow.AddHours(1),
            groupId = group.Id.ToString()
        }, ApiDriver.Json);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/Group/{group}")]
    [InlineData("/api/Group/{group}/members")]
    [InlineData("/api/Debate/active")]
    [InlineData("/api/Debate/{debate}")]
    [InlineData("/api/Debate/{debate}/arguments")]
    [InlineData("/api/Debate/{debate}/result")]
    [InlineData("/api/Debate/{debate}/votes")]
    [InlineData("/api/Team/debate/{debate}")]
    [InlineData("/api/Turn/debate/{debate}/current")]
    [InlineData("/api/Turn/debate/{debate}/history")]
    public async Task GroupData_IsNotAvailableWithoutAToken(string template)
    {
        var (_, _, debate) = await _api.SetUpTwoPlayerDebateAsync();
        var url = template.Replace("{group}", debate.GroupId.ToString()).Replace("{debate}", debate.Id.ToString());

        var response = await _api.AnonymousClient().GetAsync(url);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/Group/{group}")]
    [InlineData("/api/Group/{group}/members")]
    [InlineData("/api/Debate/active?groupId={group}")]
    [InlineData("/api/Debate/{debate}")]
    [InlineData("/api/Debate/{debate}/arguments")]
    [InlineData("/api/Debate/{debate}/result")]
    [InlineData("/api/Debate/{debate}/votes")]
    [InlineData("/api/Team/debate/{debate}")]
    [InlineData("/api/Turn/debate/{debate}/current")]
    [InlineData("/api/Turn/debate/{debate}/history")]
    public async Task GroupData_IsNotAvailableToANonMember(string template)
    {
        var (_, _, debate) = await _api.SetUpTwoPlayerDebateAsync();
        var outsider = await _api.RegisterAsync("outsider");
        var url = template.Replace("{group}", debate.GroupId.ToString()).Replace("{debate}", debate.Id.ToString());

        var response = await outsider.Client.GetAsync(url);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ActiveDebates_WithoutAGroupFilter_ListsOnlyTheGroupsOfTheCaller()
    {
        var (pro, _, debate) = await _api.SetUpTwoPlayerDebateAsync();
        var outsider = await _api.RegisterAsync("outsider");

        var mine = await pro.Client.GetFromJsonAsync<List<DebateRoundReadDto>>("/api/Debate/active", ApiDriver.Json);
        var theirs = await outsider.Client.GetFromJsonAsync<List<DebateRoundReadDto>>("/api/Debate/active", ApiDriver.Json);

        Assert.Contains(mine!, d => d.Id == debate.Id);
        Assert.DoesNotContain(theirs!, d => d.Id == debate.Id);
    }

    [Fact]
    public async Task Members_CanStillReadTheirGroupData()
    {
        var (pro, con, debate) = await _api.SetUpTwoPlayerDebateAsync();

        Assert.Equal(HttpStatusCode.OK, (await con.Client.GetAsync($"/api/Debate/{debate.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await con.Client.GetAsync($"/api/Group/{debate.GroupId}/members")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await pro.Client.GetAsync($"/api/Turn/debate/{debate.Id}/current")).StatusCode);
    }
}
