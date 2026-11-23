using DebateLeague.Application.Services.Scoring;
using DebateLeague.Domain.Entities;
using DebateLeague.Domain.Enums;

namespace DebateLeague.Tests.ApplicationTests;

public class PlayerStatsTests
{
    [Theory]
    [InlineData(true, 650, 550, DebateOutcome.Win)]
    [InlineData(false, 650, 550, DebateOutcome.Loss)]
    [InlineData(true, 400, 700, DebateOutcome.Loss)]
    [InlineData(false, 400, 700, DebateOutcome.Win)]
    [InlineData(true, 500, 500, DebateOutcome.Tie)]
    [InlineData(false, 500, 500, DebateOutcome.Tie)]
    public void OutcomeFor_FollowsTheTeamResult(bool isPro, int pro, int con, DebateOutcome expected)
    {
        Assert.Equal(expected, PlayerStats.OutcomeFor(isPro, pro, con));
    }

    [Fact]
    public void ApplyDebateOutcome_AddsOwnPoints_AndCountsEveryMember()
    {
        var proTeam = new Team { IsPro = true };
        var conTeam = new Team { IsPro = false };
        var alice = Member("alice", proTeam);
        var bob = Member("bob", conTeam);
        var carol = Member("carol", conTeam); // never argued: no points, still counted

        PlayerStats.ApplyDebateOutcome(
            new[] { alice, bob, carol },
            new Dictionary<string, int> { ["alice"] = 750, ["bob"] = 600 },
            proScore: 650, conScore: 550);

        Assert.Equal((750, 1, 1, 0), Stats(alice.User));
        Assert.Equal((600, 1, 0, 1), Stats(bob.User));
        Assert.Equal((0, 1, 0, 1), Stats(carol.User));
    }

    [Fact]
    public void ApplyDebateOutcome_OnATie_CountsTheDebateButNoWinOrLoss()
    {
        var member = Member("alice", new Team { IsPro = true });

        PlayerStats.ApplyDebateOutcome(new[] { member }, new Dictionary<string, int>(), 500, 500);

        Assert.Equal((0, 1, 0, 0), Stats(member.User));
    }

    private static TeamMember Member(string userId, Team team) =>
        new() { UserId = userId, Team = team, User = new User { Id = userId } };

    private static (int Score, int Debates, int Wins, int Losses) Stats(User u) =>
        (u.TotalScore, u.TotalDebates, u.Wins, u.Losses);
}
