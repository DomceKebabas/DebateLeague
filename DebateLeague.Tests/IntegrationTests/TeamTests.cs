using System.Net;
using System.Net.Http.Json;
using DebateLeague.Application.DTOs.Team;
using DebateLeague.Tests.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace DebateLeague.Tests.IntegrationTests;

/// <summary>Phase 3: team creation is the group owner's call, and bad requests are 4xx, not 500.</summary>
public class TeamTests : IClassFixture<DebateLeagueApiFactory>
{
    private readonly DebateLeagueApiFactory _factory;
    private readonly ApiDriver _api;

    public TeamTests(DebateLeagueApiFactory factory)
    {
        _factory = factory;
        _api = new ApiDriver(factory);
    }

    private async Task<(TestUser Owner, TestUser Member, int DebateId)> VotedDebateAsync()
    {
        var owner = await _api.RegisterAsync("owner");
        var member = await _api.RegisterAsync("member");
        var group = await _api.CreateGroupAsync(owner, member);
        var debate = await _api.CreateActiveDebateAsync(owner, group.Id);
        await _api.VoteAsync(owner, debate.Id, isPro: true);
        await _api.VoteAsync(member, debate.Id, isPro: false);
        return (owner, member, debate.Id);
    }

    [Fact]
    public async Task CreateTeams_ByANonOwner_IsForbidden_AndCreatesNothing()
    {
        var (_, member, debateId) = await VotedDebateAsync();

        var response = await member.Client.PostAsync($"/api/Team/debate/{debateId}/create-teams", null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.False(await _factory.QueryDbAsync(db => db.Teams.AnyAsync(t => t.DebateRoundId == debateId)));
    }

    [Fact]
    public async Task CreateTeams_ForAnUnknownDebate_Returns404()
    {
        var owner = await _api.RegisterAsync("owner");

        var response = await owner.Client.PostAsync("/api/Team/debate/999999/create-teams", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task CreateTeams_ByTheOwner_Works()
    {
        var (owner, _, debateId) = await VotedDebateAsync();

        var teams = await _api.CreateTeamsAsync(owner, debateId);

        Assert.Equal(2, teams.Count);
    }

    [Fact]
    public async Task CanCreateTeams_IsFalse_OnceTheDebateIsNoLongerActive()
    {
        var (owner, _, debateId) = await VotedDebateAsync();
        await _factory.QueryDbAsync(db => db.DebateRounds.Where(d => d.Id == debateId)
            .ExecuteUpdateAsync(s => s.SetProperty(d => d.Status, DebateLeague.Domain.Enums.DebateStatus.Closed)));

        var check = await owner.Client.GetFromJsonAsync<System.Text.Json.JsonElement>(
            $"/api/Team/debate/{debateId}/can-create", ApiDriver.Json);

        Assert.False(check.GetProperty("canCreate").GetBoolean());
    }

    [Fact]
    public async Task DeclineLeadership_AsTheOnlyTeamMember_Returns400()
    {
        var (owner, _, debateId) = await VotedDebateAsync();
        await _api.CreateTeamsAsync(owner, debateId);
        var myTeam = await owner.Client.GetFromJsonAsync<TeamReadDto>($"/api/Team/debate/{debateId}/my-team", ApiDriver.Json);

        var response = await owner.Client.PostAsync($"/api/Team/{myTeam!.Id}/decline-leadership", null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task WordUsageEndpoint_NoLongerExists()
    {
        var (owner, _, debateId) = await VotedDebateAsync();
        var teams = await _api.CreateTeamsAsync(owner, debateId);

        var response = await owner.Client.PutAsJsonAsync($"/api/Team/member/{teams[0].Members[0].Id}/words",
            new { wordsUsed = 5 }, ApiDriver.Json);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
