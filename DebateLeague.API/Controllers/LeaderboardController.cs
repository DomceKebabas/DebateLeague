using DebateLeague.API.Contracts;
using DebateLeague.Application.DTOs.Leaderboard;
using System.Security.Claims;
using DebateLeague.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DebateLeague.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class LeaderboardController : ControllerBase
{
    private readonly ILeaderboardService _leaderboardService;

    public LeaderboardController(ILeaderboardService leaderboardService)
    {
        _leaderboardService = leaderboardService;
    }

    [HttpGet("global")]
    [Authorize]
    [ProducesResponseType<List<LeaderboardEntryDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetGlobalLeaderboard([FromQuery] int top = 100)
    {
        var leaderboard = await _leaderboardService.GetGlobalLeaderboardAsync(top);
        return Ok(leaderboard);
    }

    [HttpGet("group/{groupId}")]
    [Authorize]
    [ProducesResponseType<List<LeaderboardEntryDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetGroupLeaderboard(int groupId, [FromQuery] int top = 100)
    {
        var leaderboard = await _leaderboardService.GetGroupLeaderboardAsync(groupId, top);
        return Ok(leaderboard);
    }

    [HttpGet("user/{userId}/stats")]
    [Authorize]
    [ProducesResponseType<UserStatsDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUserStats(string userId, [FromQuery] int? groupId = null)
    {
        var stats = await _leaderboardService.GetUserStatsAsync(userId, groupId);
        
        if (stats == null)
            return NotFound(new { message = "User not found" });

        return Ok(stats);
    }

    [HttpGet("user/{userId}/rank")]
    [Authorize]
    [ProducesResponseType<RankResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUserRank(string userId, [FromQuery] int? groupId = null)
    {
        var rank = await _leaderboardService.GetUserRankAsync(userId, groupId);
        return Ok(new RankResponse(rank));
    }
}