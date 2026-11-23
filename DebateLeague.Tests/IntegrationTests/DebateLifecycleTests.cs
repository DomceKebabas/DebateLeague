using System.Net;
using System.Net.Http.Json;
using DebateLeague.Application.DTOs.DebateRound;
using DebateLeague.Domain.Enums;
using DebateLeague.Tests.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace DebateLeague.Tests.IntegrationTests;

/// <summary>Phase 3: a debate's status follows from its dates and the game flow, never from a client.</summary>
public class DebateLifecycleTests : IClassFixture<DebateLeagueApiFactory>
{
    private readonly DebateLeagueApiFactory _factory;
    private readonly ApiDriver _api;

    public DebateLifecycleTests(DebateLeagueApiFactory factory)
    {
        _factory = factory;
        _api = new ApiDriver(factory);
    }

    private static Task<HttpResponseMessage> CreateDebateAsync(TestUser owner, int groupId, DateTime start, DateTime end) =>
        owner.Client.PostAsJsonAsync("/api/Debate", new
        {
            topic = "Lifecycle topic",
            startDate = start,
            endDate = end,
            groupId = groupId.ToString()
        }, ApiDriver.Json);

    [Fact]
    public async Task FutureDebate_IsUpcoming_ThenTheWorkerActivatesItWhenItsStartArrives()
    {
        var owner = await _api.RegisterAsync("owner");
        var group = await _api.CreateGroupAsync(owner);
        var response = await CreateDebateAsync(owner, group.Id, DateTime.UtcNow.AddHours(1), DateTime.UtcNow.AddHours(2));
        var debate = (await response.Content.ReadFromJsonAsync<DebateRoundReadDto>(ApiDriver.Json))!;
        Assert.Equal(DebateStatus.Upcoming, debate.Status);

        // Voting is closed until the debate starts.
        var early = await owner.Client.PostAsJsonAsync($"/api/Debate/{debate.Id}/vote", new { isPro = true }, ApiDriver.Json);
        Assert.Equal(HttpStatusCode.BadRequest, early.StatusCode);

        // Time passes: the start date is now in the past.
        await _factory.QueryDbAsync(db => db.DebateRounds.Where(d => d.Id == debate.Id)
            .ExecuteUpdateAsync(s => s.SetProperty(d => d.StartDate, DateTime.UtcNow.AddMinutes(-1))));

        await _api.WaitForStatusAsync(owner, debate.Id, DebateStatus.Active);
        var vote = await owner.Client.PostAsJsonAsync($"/api/Debate/{debate.Id}/vote", new { isPro = true }, ApiDriver.Json);
        Assert.Equal(HttpStatusCode.OK, vote.StatusCode);
    }

    [Fact]
    public async Task UpdateDebate_IgnoresTheStatusSentByTheClient()
    {
        var owner = await _api.RegisterAsync("owner");
        var group = await _api.CreateGroupAsync(owner);
        var debate = await _api.CreateActiveDebateAsync(owner, group.Id);

        var response = await owner.Client.PutAsJsonAsync($"/api/Debate/{debate.Id}", new
        {
            topic = "Renamed topic",
            startDate = debate.StartDate,
            endDate = debate.EndDate.AddHours(1),
            status = "Evaluated"
        }, ApiDriver.Json);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = (await response.Content.ReadFromJsonAsync<DebateRoundReadDto>(ApiDriver.Json))!;
        Assert.Equal(DebateStatus.Active, updated.Status);
        Assert.Equal("Renamed topic", updated.Topic);
    }

    [Fact]
    public async Task UpdateDebate_WithEndBeforeStart_Returns400()
    {
        var owner = await _api.RegisterAsync("owner");
        var group = await _api.CreateGroupAsync(owner);
        var debate = await _api.CreateActiveDebateAsync(owner, group.Id);

        var response = await owner.Client.PutAsJsonAsync($"/api/Debate/{debate.Id}", new
        {
            topic = debate.Topic,
            startDate = debate.EndDate,
            endDate = debate.StartDate,
            status = "Active"
        }, ApiDriver.Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UpdateDebate_AfterEvaluation_Returns409()
    {
        var (pro, _, debate) = await _api.PlayTwoPlayerDebateAsync();
        await _api.WaitForStatusAsync(pro, debate.Id, DebateStatus.Evaluated);

        var response = await pro.Client.PutAsJsonAsync($"/api/Debate/{debate.Id}", new
        {
            topic = "Too late",
            startDate = debate.StartDate,
            endDate = debate.EndDate,
            status = "Active"
        }, ApiDriver.Json);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task UpdateDebate_ByAnotherMember_IsRejected()
    {
        var (pro, con, debate) = await _api.SetUpTwoPlayerDebateAsync();

        var response = await con.Client.PutAsJsonAsync($"/api/Debate/{debate.Id}", new
        {
            topic = "Hijacked",
            startDate = debate.StartDate,
            endDate = debate.EndDate,
            status = "Active"
        }, ApiDriver.Json);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(debate.Topic, (await _api.GetDebateAsync(pro, debate.Id)).Topic);
    }
}
