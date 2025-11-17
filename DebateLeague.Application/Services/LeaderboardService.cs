using DebateLeague.Application.Data;
using DebateLeague.Application.DTOs.Leaderboard;
using DebateLeague.Application.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace DebateLeague.Application.Services;

public class LeaderboardService : ILeaderboardService
{
    private readonly DebateDbContext _context;

    public LeaderboardService(DebateDbContext context)
    {
        _context = context;
    }

    public async Task<List<LeaderboardEntryDto>> GetGlobalLeaderboardAsync(int top = 100)
    {
        var users = await _context.Users
            .OrderByDescending(u => u.TotalScore)
            .Take(top)
            .ToListAsync();

        return users.Select((u, index) => new LeaderboardEntryDto
        {
            UserId = u.Id,
            Username = u.Username,
            TotalScore = u.TotalScore,
            Wins = u.Wins,
            Losses = u.Losses,
            TotalDebates = u.TotalDebates,
            WinRate = u.TotalDebates > 0 ? (double)u.Wins / u.TotalDebates * 100 : 0,
            AverageScore = u.TotalDebates > 0 ? u.TotalScore / u.TotalDebates : 0,
            Rank = index + 1
        }).ToList();
    }

    public async Task<List<LeaderboardEntryDto>> GetGroupLeaderboardAsync(int groupId, int top = 100)
    {
        // Get users who are members of this group
        var groupMemberIds = await _context.GroupMembers
            .Where(gm => gm.GroupId == groupId)
            .Select(gm => gm.UserId)
            .ToListAsync();

        // Get debates in this group
        var groupDebateIds = await _context.DebateRounds
            .Where(d => d.GroupId == groupId)
            .Select(d => d.Id)
            .ToListAsync();

        // Calculate group-specific stats
        var userStats = new List<LeaderboardEntryDto>();

        foreach (var userId in groupMemberIds)
        {
            var evaluations = await _context.IndividualEvaluations
                .Where(e => e.UserId == userId && groupDebateIds.Contains(e.DebateRoundId))
                .ToListAsync();

            if (!evaluations.Any())
                continue;

            var totalScore = evaluations.Sum(e => e.TotalScore);
            var wins = await CountWinsInGroupAsync(userId, groupDebateIds);
            var totalDebates = evaluations.Select(e => e.DebateRoundId).Distinct().Count();

            var user = await _context.Users.FindAsync(userId);
            if (user == null)
                continue;

            userStats.Add(new LeaderboardEntryDto
            {
                UserId = userId,
                Username = user.Username,
                TotalScore = totalScore,
                Wins = wins,
                Losses = totalDebates - wins,
                TotalDebates = totalDebates,
                WinRate = totalDebates > 0 ? (double)wins / totalDebates * 100 : 0,
                AverageScore = totalDebates > 0 ? totalScore / totalDebates : 0
            });
        }

        var rankedStats = userStats
            .OrderByDescending(s => s.TotalScore)
            .Take(top)
            .Select((s, index) =>
            {
                s.Rank = index + 1;
                return s;
            })
            .ToList();

        return rankedStats;
    }

    public async Task<UserStatsDto?> GetUserStatsAsync(string userId, int? groupId = null)
    {
        var user = await _context.Users.FindAsync(userId);
        if (user == null)
            return null;

        var globalRank = await GetUserRankAsync(userId, null);
        int? groupRank = null;

        if (groupId.HasValue)
        {
            groupRank = await GetUserRankAsync(userId, groupId.Value);
        }

        return new UserStatsDto
        {
            UserId = user.Id,
            Username = user.Username,
            TotalScore = user.TotalScore,
            Wins = user.Wins,
            Losses = user.Losses,
            TotalDebates = user.TotalDebates,
            WinRate = user.TotalDebates > 0 ? (double)user.Wins / user.TotalDebates * 100 : 0,
            AverageScore = user.TotalDebates > 0 ? user.TotalScore / user.TotalDebates : 0,
            GlobalRank = globalRank,
            GroupRank = groupRank
        };
    }

    public async Task<int> GetUserRankAsync(string userId, int? groupId = null)
    {
        if (groupId.HasValue)
        {
            var leaderboard = await GetGroupLeaderboardAsync(groupId.Value);
            var entry = leaderboard.FirstOrDefault(e => e.UserId == userId);
            return entry?.Rank ?? 0;
        }
        else
        {
            var rank = await _context.Users
                .Where(u => u.TotalScore > (
                    _context.Users.Where(x => x.Id == userId).Select(x => x.TotalScore).FirstOrDefault()
                ))
                .CountAsync();

            return rank + 1;
        }
    }

public async Task UpdateUserStatsAfterDebateAsync(int debateId)
{
    Console.WriteLine($"========== Updating leaderboard for debate {debateId} ==========");
    
    // Get debate result
    var result = await _context.AIResults
        .FirstOrDefaultAsync(r => r.DebateRoundId == debateId);

    if (result == null)
    {
        Console.WriteLine($"❌ No AI result found for debate {debateId}");
        return;
    }

    Console.WriteLine($"✅ Found result - PRO: {result.ProScore}, CON: {result.ConScore}");

    // Get teams
    var teams = await _context.Teams
        .Include(t => t.Members)
        .ThenInclude(m => m.User)
        .Where(t => t.DebateRoundId == debateId)
        .ToListAsync();

    if (teams.Count != 2)
    {
        Console.WriteLine($"❌ Expected 2 teams, found {teams.Count}");
        return;
    }

    var proTeam = teams.FirstOrDefault(t => t.IsPro);
    var conTeam = teams.FirstOrDefault(t => !t.IsPro);

    // Determine winner
    var proWon = result.ProScore > result.ConScore;
    var conWon = result.ConScore > result.ProScore;
    var tie = result.ProScore == result.ConScore;

    Console.WriteLine($"Winner: {(proWon ? "PRO" : conWon ? "CON" : "TIE")}");

    // Get individual evaluations
    var individualEvaluations = await _context.IndividualEvaluations
        .Where(e => e.DebateRoundId == debateId)
        .ToListAsync();

    Console.WriteLine($"✅ Found {individualEvaluations.Count} individual evaluations");

    // Update PRO team members
    foreach (var member in proTeam.Members)
    {
        var user = await _context.Users.FindAsync(member.UserId);
        if (user == null)
        {
            Console.WriteLine($"⚠️ User {member.UserId} not found");
            continue;
        }

        // Add individual points
        var evaluation = individualEvaluations.FirstOrDefault(e => e.UserId == member.UserId);
        if (evaluation != null)
        {
            user.TotalScore += evaluation.TotalScore;
            Console.WriteLine($"✅ {user.Username} (PRO): +{evaluation.TotalScore} points (Total: {user.TotalScore})");
        }

        // Update win/loss/tie
        if (proWon)
        {
            user.Wins += 1;
            Console.WriteLine($"   W: {user.Wins}");
        }
        else if (conWon)
        {
            user.Losses += 1;
            Console.WriteLine($"   L: {user.Losses}");
        }

        user.TotalDebates += 1;
    }

    // Update CON team members
    foreach (var member in conTeam.Members)
    {
        var user = await _context.Users.FindAsync(member.UserId);
        if (user == null)
        {
            Console.WriteLine($"⚠️ User {member.UserId} not found");
            continue;
        }

        // Add individual points
        var evaluation = individualEvaluations.FirstOrDefault(e => e.UserId == member.UserId);
        if (evaluation != null)
        {
            user.TotalScore += evaluation.TotalScore;
            Console.WriteLine($"✅ {user.Username} (CON): +{evaluation.TotalScore} points (Total: {user.TotalScore})");
        }

        // Update win/loss/tie
        if (conWon)
        {
            user.Wins += 1;
            Console.WriteLine($"   W: {user.Wins}");
        }
        else if (proWon)
        {
            user.Losses += 1;
            Console.WriteLine($"   L: {user.Losses}");
        }

        user.TotalDebates += 1;
    }

    await _context.SaveChangesAsync();
    Console.WriteLine($"========== Leaderboard updated for {proTeam.Members.Count + conTeam.Members.Count} users ==========");
}

    private async Task<int> CountWinsInGroupAsync(string userId, List<int> debateIds)
    {
        int wins = 0;

        foreach (var debateId in debateIds)
        {
            var result = await _context.AIResults
                .FirstOrDefaultAsync(r => r.DebateRoundId == debateId);

            if (result == null)
                continue;

            var userTeam = await _context.TeamMembers
                .Include(tm => tm.Team)
                .Where(tm => tm.UserId == userId && tm.Team.DebateRoundId == debateId)
                .Select(tm => tm.Team)
                .FirstOrDefaultAsync();

            if (userTeam == null)
                continue;

            var teamWon = (userTeam.IsPro && result.ProScore > result.ConScore) ||
                         (!userTeam.IsPro && result.ConScore > result.ProScore);

            if (teamWon)
                wins++;
        }

        return wins;
    }
}