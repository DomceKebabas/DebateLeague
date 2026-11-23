using System.Net.Http.Json;
using DebateLeague.Application.DTOs.Leaderboard;
using DebateLeague.Domain.Enums;
using DebateLeague.Tests.IntegrationTests.Infrastructure;

namespace DebateLeague.Tests.IntegrationTests;

public class LeaderboardTests : IClassFixture<DebateLeagueApiFactory>
{
    private readonly ApiDriver _api;

    public LeaderboardTests(DebateLeagueApiFactory factory) => _api = new ApiDriver(factory);

    [Fact]
    public async Task GroupLeaderboard_RanksPlayersWithWinsAndLosses()
    {
        var (pro, con, debate) = await _api.PlayTwoPlayerDebateAsync();
        await _api.WaitForStatusAsync(pro, debate.Id, DebateStatus.Evaluated);

        var board = await pro.Client.GetFromJsonAsync<List<LeaderboardEntryDto>>(
            $"/api/Leaderboard/group/{debate.GroupId}", ApiDriver.Json);

        Assert.Equal(2, board!.Count);
        Assert.Equal(new[] { 1, 2 }, board.Select(e => e.Rank));
        // The mock scorer always gives PRO the win (650 to 550).
        var proEntry = board.Single(e => e.UserId == pro.Id);
        var conEntry = board.Single(e => e.UserId == con.Id);
        Assert.Equal((1, 0, 1), (proEntry.Wins, proEntry.Losses, proEntry.TotalDebates));
        Assert.Equal((0, 1, 1), (conEntry.Wins, conEntry.Losses, conEntry.TotalDebates));
        Assert.Equal(100.0, proEntry.WinRate);
    }

    [Fact]
    public async Task GroupLeaderboard_ForAGroupWithNoDebates_IsEmpty()
    {
        var owner = await _api.RegisterAsync("owner");
        var group = await _api.CreateGroupAsync(owner);

        var board = await owner.Client.GetFromJsonAsync<List<LeaderboardEntryDto>>(
            $"/api/Leaderboard/group/{group.Id}", ApiDriver.Json);

        Assert.Empty(board!);
    }

    [Fact]
    public async Task Top_IsClamped_ToAtLeastOne()
    {
        var (pro, _, debate) = await _api.PlayTwoPlayerDebateAsync();
        await _api.WaitForStatusAsync(pro, debate.Id, DebateStatus.Evaluated);

        var board = await pro.Client.GetFromJsonAsync<List<LeaderboardEntryDto>>(
            $"/api/Leaderboard/group/{debate.GroupId}?top=-3", ApiDriver.Json);

        Assert.Single(board!);
    }
}
