using DebateLeague.Domain.Entities;
using DebateLeague.Domain.Exceptions;

namespace DebateLeague.Tests.DomainTests;

public class TeamMemberWordBudgetTests
{
    private static (Team Team, TeamMember A, TeamMember B) NewTeam(int wordLimit = 1000, int allocation = 300)
    {
        var team = new Team { Id = 1, WordLimit = wordLimit };
        var a = new TeamMember { Id = 1, TeamId = 1, Team = team, WordsAllocated = allocation };
        var b = new TeamMember { Id = 2, TeamId = 1, Team = team, WordsAllocated = allocation };
        team.Members.Add(a);
        team.Members.Add(b);
        return (team, a, b);
    }

    [Fact]
    public void SpendWords_UpdatesMemberAndTeamTotals()
    {
        var (team, a, b) = NewTeam();

        a.SpendWords(120);
        b.SpendWords(80);

        Assert.Equal(120, a.WordsUsed);
        Assert.Equal(80, b.WordsUsed);
        Assert.Equal(200, team.TotalWordsUsed);
    }

    [Fact]
    public void SpendWords_OverPersonalAllocation_Throws_AndChangesNothing()
    {
        var (team, a, _) = NewTeam(allocation: 300);

        var ex = Assert.Throws<DomainException>(() => a.SpendWords(301));

        Assert.Contains("your word limit", ex.Message);
        Assert.Equal(0, a.WordsUsed);
        Assert.Equal(0, team.TotalWordsUsed);
    }

    [Fact]
    public void SpendWords_OverTeamLimit_Throws_AndChangesNothing()
    {
        var (team, a, b) = NewTeam(wordLimit: 400, allocation: 300);
        a.SpendWords(300);

        var ex = Assert.Throws<DomainException>(() => b.SpendWords(101));

        Assert.Contains("team word limit", ex.Message);
        Assert.Equal(0, b.WordsUsed);
        Assert.Equal(300, team.TotalWordsUsed);
    }

    [Fact]
    public void ReplaceWords_SwapsOldCountForNew()
    {
        var (team, a, _) = NewTeam();
        a.SpendWords(100);

        a.ReplaceWords(100, 250);

        Assert.Equal(250, a.WordsUsed);
        Assert.Equal(250, team.TotalWordsUsed);
    }

    [Fact]
    public void ReplaceWords_WhenNewCountExceedsAllocation_Throws_AndKeepsOldState()
    {
        var (team, a, _) = NewTeam(allocation: 300);
        a.SpendWords(100);

        Assert.Throws<DomainException>(() => a.ReplaceWords(100, 301));

        Assert.Equal(100, a.WordsUsed);
        Assert.Equal(100, team.TotalWordsUsed);
    }

    [Fact]
    public void RefundWords_NeverGoesBelowZero()
    {
        var (team, a, _) = NewTeam();
        a.SpendWords(50);

        a.RefundWords(80);

        Assert.Equal(0, a.WordsUsed);
        Assert.Equal(0, team.TotalWordsUsed);
    }

    [Fact]
    public void OverrideWordsUsed_RecomputesTeamTotalFromAllMembers()
    {
        var (team, a, b) = NewTeam();
        a.SpendWords(100);
        b.SpendWords(50);

        a.OverrideWordsUsed(200);

        Assert.Equal(200, a.WordsUsed);
        Assert.Equal(250, team.TotalWordsUsed);
    }
}
