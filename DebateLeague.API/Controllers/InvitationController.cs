using DebateLeague.API.Contracts;
using DebateLeague.Application.DTOs.Invitation;
using DebateLeague.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using System.ComponentModel.DataAnnotations;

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
    [ProducesResponseType<InvitationReadDto>(StatusCodes.Status200OK)]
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
    [ProducesResponseType<List<InvitationReadDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetGroupInvitations(int groupId)
    {
        return Ok(await _invitationService.GetGroupInvitationsAsync(groupId));
    }

    [HttpGet("mine")]
    [Authorize]
    [ProducesResponseType<List<InvitationReadDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyInvitations()
    {
        var userId = _currentUser.UserId;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        return Ok(await _invitationService.GetMyInvitationsAsync(userId));
    }

    [HttpPost("{code}/accept")]
    [Authorize]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> AcceptInvitation(string code)
    {
        var userId = _currentUser.UserId;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();
        
        var success = await _invitationService.AcceptInvitationAsync(code, userId);

        if (!success)
            return BadRequest(new { message = " Failed to accept invitation. Check if invitation is legit." });
        
        return Ok(new MessageResponse("Successfully joined the group."));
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
    [ProducesResponseType<MessageResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> InviteByUsername([FromBody] InviteUserRequest request)
    {
        var userId = _currentUser.UserId;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var success = await _invitationService.InviteByUsernameAsync(request.GroupId, request.Username, userId);
        
        if (!success)
            return BadRequest(new { message = "Failed to invite user. User doesn't exist with this username" });

        return Ok(new MessageResponse("Succesfully invited the user."));
    }

}

public class InviteUserRequest
{
    [Range(1, int.MaxValue)]
    public int GroupId { get; set; }

    [Required, StringLength(30)]
    public string Username { get; set; } = string.Empty;
}