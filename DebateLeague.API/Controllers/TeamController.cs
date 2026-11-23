using DebateLeague.Application.Interfaces;
using DebateLeague.Domain.Exceptions;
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
    public async Task<IActionResult> CreateTeamsFromVotes(int debateId)
    {
        try
        {
            var teams = await _teamService.CreateTeamsFromVotesAsync(debateId);
            return Ok(teams);
        }
        catch (ForbiddenException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
        catch (NotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("debate/{debateId}")]
    [Authorize]
    public async Task<IActionResult> GetDebateTeams(int debateId)
    {
        var teams = await _teamService.GetDebateTeamsAsync(debateId);
        return Ok(teams);
    }

    [HttpGet("debate/{debateId}/my-team")]
    [Authorize]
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
    public async Task<IActionResult> DeclineLeadership(int teamId)
    {
        var userId = _currentUser.UserId;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        bool success;
        try
        {
            success = await _teamService.DeclineLeadershipAsync(teamId, userId);
        }
        catch (DomainException ex)
        {
            return BadRequest(new { message = ex.Message });
        }

        if (!success)
            return BadRequest(new { message = "Failed to decline leadership" });

        return Ok(new { message = "Leadership transferred successfully" });
    }

    [HttpGet("debate/{debateId}/can-create")]
    [Authorize]
    public async Task<IActionResult> CanCreateTeams(int debateId)
    {
        try
        {
            var (canCreate, message) = await _teamService.CanCreateTeamsAsync(debateId);
            return Ok(new { canCreate, message });
        }
        catch (Exception ex)
        {
            return BadRequest(new { canCreate = false, message = ex.Message });
        }
    }
}