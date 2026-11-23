using DebateLeague.Application.DTOs.Invitation;
using DebateLeague.Application.Interfaces;
using DebateLeague.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DebateLeague.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class InvitationController : ControllerBase
{
    private readonly IInvitationService _invitationService;
    private readonly ICurrentUser _currentUser;

    public InvitationController(IInvitationService invitationService, ICurrentUser currentUser)
    {
        _currentUser = currentUser;
        _invitationService = invitationService;
    }

    [HttpPost]
    [Authorize]
    public async Task<IActionResult> CreateInvitation([FromBody] InvitationCreateDto dto)
    {
        var userId = _currentUser.UserId;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();
        
        var invitation = await _invitationService.CreateInvitationAsync(dto.GroupId, userId);
        
        if (invitation == null)
            return BadRequest(new { message = "Failed to create invitation. Only group owner can created invitations."});

        return Ok(invitation);
    }

    [HttpGet("group/{groupId}")]
    [Authorize]
    public async Task<IActionResult> GetGroupInvitations(int groupId)
    {
        try
        {
            var invitations = await _invitationService.GetGroupInvitationsAsync(groupId);
            return Ok(invitations);
        }
        catch (NotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ForbiddenException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
    }

    [HttpGet("mine")]
    [Authorize]
    public async Task<IActionResult> GetMyInvitations()
    {
        var userId = _currentUser.UserId;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        return Ok(await _invitationService.GetMyInvitationsAsync(userId));
    }

    [HttpPost("{code}/accept")]
    [Authorize]
    public async Task<IActionResult> AcceptInvitation(string code)
    {
        var userId = _currentUser.UserId;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();
        
        bool success;
        try
        {
            success = await _invitationService.AcceptInvitationAsync(code, userId);
        }
        catch (ForbiddenException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
        
        if (!success)
            return BadRequest(new { message = " Failed to accept invitation. Check if invitation is legit." });
        
        return Ok(new { message = "Successfully joined the group." });
    }
    
    [HttpDelete("{code}")]
    [Authorize]
    public async Task<IActionResult> RevokeInvitation(string code)
    {
        var userId = _currentUser.UserId;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var success = await _invitationService.RevokeInvitationAsync(code, userId);
        
        if (!success)
            return BadRequest(new { message = "Failed to revoke invitation" });

        return NoContent();
    }

    [HttpPost("invite-user")]
    [Authorize]
    public async Task<IActionResult> InviteByUsername([FromBody] InviteUserRequest request)
    {
        var userId = _currentUser.UserId;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var success = await _invitationService.InviteByUsernameAsync(request.GroupId, request.Username, userId);
        
        if (!success)
            return BadRequest(new { message = "Failed to invite user. User doesn't exist with this username" });

        return Ok(new { message = "Succesfully invited the user." });
    }

}

public class InviteUserRequest
{
    public int GroupId { get; set; }
    public string Username { get; set; } = string.Empty;
}