using DebateLeague.Domain.Exceptions;

namespace DebateLeague.Domain.Entities;

public class TeamMember
{
    public int Id { get; set; }
    public int TeamId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public bool IsLeader { get; set; } = false;
    public int TurnOrder {  get; set; } // 1, 2, 3

    /// <summary>Changed only through SpendWords / ReplaceWords / RefundWords, which enforce the budgets.</summary>
    public int WordsUsed { get; private set; } = 0;
    public int WordsAllocated { get; set; } = 300;
    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;

    //Navigation properties
    public User User  { get; set; } = null!;
    public Team Team { get; set; } = null!;

    /// <summary>
    /// Spends words from this member's allocation and the team's shared budget.
    /// Requires <see cref="Team"/> to be loaded. Throws if either budget would be exceeded.
    /// </summary>
    public void SpendWords(int words) => ReplaceWords(0, words);

    /// <summary>
    /// Replaces previously spent words (e.g. when an argument is edited). Validates both
    /// budgets before changing anything, so a rejected edit leaves the state untouched.
    /// </summary>
    public void ReplaceWords(int oldWords, int newWords)
    {
        if (oldWords < 0 || newWords < 0)
            throw new DomainException("Word counts cannot be negative.");

        var memberTotal = WordsUsed - oldWords + newWords;
        if (memberTotal > WordsAllocated)
            throw new DomainException(
                $"Argument exceeds your word limit. Used: {newWords}, Limit: {WordsAllocated - (WordsUsed - oldWords)}");

        var teamTotal = Team.TotalWordsUsed - oldWords + newWords;
        if (teamTotal > Team.WordLimit)
            throw new DomainException(
                $"Argument exceeds team word limit. Needed: {newWords}, Remaining: {Team.WordLimit - (Team.TotalWordsUsed - oldWords)}");

        WordsUsed = memberTotal;
        Team.SetTotalWordsUsed(teamTotal);
    }

    /// <summary>Gives words back (e.g. when an argument is deleted). Never goes below zero.</summary>
    public void RefundWords(int words)
    {
        WordsUsed = Math.Max(0, WordsUsed - words);
        Team.SetTotalWordsUsed(Math.Max(0, Team.TotalWordsUsed - words));
    }
}
