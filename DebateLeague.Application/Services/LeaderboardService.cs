
using DebateLeague.Application.DTOs.Leaderboard;
using DebateLeague.Application.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace DebateLeague.Application.Services;

public class LeaderboardService : ILeaderboardService
{
    private readonly IAppDbContext _context;

    public LeaderboardService(IAppDbContext context)
    {
        _context = context;
    }

    private const int MaxTop = 100;

    private static int ClampTop(int top) => Math.Clamp(top, 1, MaxTop);

    public async Task<List<LeaderboardEntryDto>> GetGlobalLeaderboardAsync(int top = 100)
    {
        top = ClampTop(top);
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
        top = ClampTop(top);

        // A fixed number of queries, however many members and debates the group has.
        var groupMemberIds = await _context.GroupMembers
            .Where(gm => gm.GroupId == groupId)
            .Select(gm => gm.UserId)
            .ToListAsync();

        var groupDebateIds = await _context.DebateRounds
            .Where(d => d.GroupId == groupId)
            .Select(d => d.Id)
            .ToListAsync();

        var evaluations = await _context.IndividualEvaluations
            .Where(e => groupMemberIds.Contains(e.UserId) && groupDebateIds.Contains(e.DebateRoundId))
            .Select(e => new { e.UserId, e.DebateRoundId, e.TotalScore })
            .ToListAsync();

        // Who was on which side, and how each debate ended.
        var sides = await _context.TeamMembers
            .Where(tm => groupMemberIds.Contains(tm.UserId) && groupDebateIds.Contains(tm.Team.DebateRoundId))
            .Select(tm => new { tm.UserId, tm.Team.DebateRoundId, tm.Team.IsPro })
            .ToListAsync();

        var results = await _context.AIResults
            .Where(r => groupDebateIds.Contains(r.DebateRoundId))
            .Select(r => new { r.DebateRoundId, r.ProScore, r.ConScore })
            .ToDictionaryAsync(r => r.DebateRoundId);

        var winsByUser = sides
            .Where(s => results.TryGetValue(s.DebateRoundId, out var r) &&
                        (s.IsPro ? r.ProScore > r.ConScore : r.ConScore > r.ProScore))
            .GroupBy(s => s.UserId)
            .ToDictionary(g => g.Key, g => g.Count());

        var usernames = await _context.Users
            .Where(u => groupMemberIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.Username);

        var userStats = new List<LeaderboardEntryDto>();
        foreach (var byUser in evaluations.GroupBy(e => e.UserId))
        {
            if (!usernames.TryGetValue(byUser.Key, out var username))
                continue;

            var totalScore = byUser.Sum(e => e.TotalScore);
            var wins = winsByUser.GetValueOrDefault(byUser.Key);
            var totalDebates = byUser.Select(e => e.DebateRoundId).Distinct().Count();

            userStats.Add(new LeaderboardEntryDto
            {
                UserId = byUser.Key,
                Username = username,
                TotalScore = totalScore,
                Wins = wins,
                Losses = totalDebates - wins,
                TotalDebates = totalDebates,
                WinRate = totalDebates > 0 ? (double)wins / totalDebates * 100 : 0,
                AverageScore = totalDebates > 0 ? totalScore / totalDebates : 0
            });
        }

        return userStats
            .OrderByDescending(s => s.TotalScore)
            .Take(top)
            .Select((s, index) =>
            {
                s.Rank = index + 1;
                return s;
            })
            .ToList();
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
}
