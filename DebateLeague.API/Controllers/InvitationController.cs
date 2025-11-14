using System.Security.Claims;
using DebateLeague.Application.DTOs.Invitation;
using DebateLeague.Application.Interfaces;
using DebateLeague.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DebateLeague.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class InvitationController : ControllerBase
{
    private readonly IInvitationService _invitationService;

    public InvitationController(IInvitationService invitationService)
    {
        _invitationService = invitationService;
    }

    [HttpPost]
    [Authorize]
    public async Task<IActionResult> CreateInvitation([FromBody] InvitationCreateDto dto)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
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
        var invitation = await _invitationService.GetGroupInvitationsAsync(groupId);
        return Ok(invitation);
    }

    [HttpPost("{code}/accept")]
    [Authorize]
    public async Task<IActionResult> AcceptInvitation(string code)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();
        
        var success = await _invitationService.AcceptInvitationAsync(code, userId);
        
        if (!success)
            return BadRequest(new { message = " Failed to accept invitation. Check if invitation is legit." });
        
        return Ok(new { message = "Successfully joined the group." });
    }
    
    [HttpDelete("{code}")]
    [Authorize]
    public async Task<IActionResult> RevokeInvitation(string code)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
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
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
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