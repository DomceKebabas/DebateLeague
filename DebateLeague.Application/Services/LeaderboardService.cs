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
        // Get debate result
        var result = await _context.AIResults
            .FirstOrDefaultAsync(r => r.DebateRoundId == debateId);

        if (result == null)
            return;

        // Get teams
        var teams = await _context.Teams
            .Include(t => t.Members)
            .Where(t => t.DebateRoundId == debateId)
            .ToListAsync();

        var proTeam = teams.FirstOrDefault(t => t.IsPro);
        var conTeam = teams.FirstOrDefault(t => !t.IsPro);

        if (proTeam == null || conTeam == null)
            return;

        // Determine winning team
        var proWon = result.ProScore > result.ConScore;
        var winningTeam = proWon ? proTeam : conTeam;
        var losingTeam = proWon ? conTeam : proTeam;

        // Update stats for winners
        foreach (var member in winningTeam.Members)
        {
            var user = await _context.Users.FindAsync(member.UserId);
            if (user != null)
            {
                user.Wins += 1;
                user.TotalDebates += 1;
            }
        }

        // Update stats for losers
        foreach (var member in losingTeam.Members)
        {
            var user = await _context.Users.FindAsync(member.UserId);
            if (user != null)
            {
                user.Losses += 1;
                user.TotalDebates += 1;
            }
        }

        await _context.SaveChangesAsync();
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