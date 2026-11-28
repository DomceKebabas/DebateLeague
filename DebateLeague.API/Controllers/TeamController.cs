using DebateLeague.API.Contracts;
using DebateLeague.Application.DTOs.Team;
using DebateLeague.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DebateLeague.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TeamController : ControllerBase
{
    private readonly ITeamService _teamService;
    private readonly ICurrentUser _currentUser;

    public TeamController(ITeamService teamService, ICurrentUser currentUser)
    {
        _currentUser = currentUser;
        _teamService = teamService;
    }

    [HttpPost("debate/{debateId}/create-teams")]
    [Authorize]
    [ProducesResponseType<List<TeamReadDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> CreateTeamsFromVotes(int debateId)
    {
        var teams = await _teamService.CreateTeamsFromVotesAsync(debateId);
        return Ok(teams);
    }

    [HttpGet("debate/{debateId}")]
    [Authorize]
    [ProducesResponseType<List<TeamReadDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDebateTeams(int debateId)
    {
        var teams = await _teamService.GetDebateTeamsAsync(debateId);
        return Ok(teams);
    }

    [HttpGet("debate/{debateId}/my-team")]
    [Authorize]
    [ProducesResponseType<TeamReadDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyTeam(int debateId)
    {
        var userId = _currentUser.UserId;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var team = await _teamService.GetUserTeamAsync(debateId, userId);
        
        if (team == null)
            return NotFound(new { message = "You are not in any team for this debate" });

        return Ok(team);
    }
    
    [HttpPost("{teamId}/decline-leadership")]
    [Authorize]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> DeclineLeadership(int teamId)
    {
        var userId = _currentUser.UserId;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var success = await _teamService.DeclineLeadershipAsync(teamId, userId);

        if (!success)
            return BadRequest(new { message = "Failed to decline leadership" });

        return Ok(new MessageResponse("Leadership transferred successfully"));
    }

    [HttpGet("debate/{debateId}/can-create")]
    [Authorize]
    [ProducesResponseType<CanCreateTeamsResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> CanCreateTeams(int debateId)
    {
        var (canCreate, message) = await _teamService.CanCreateTeamsAsync(debateId);
        return Ok(new CanCreateTeamsResponse(canCreate, message));
    }
}
