using System.Security.Claims;
using DebateLeague.Application.DTOs.Group;
using DebateLeague.Application.DTOs.GroupMember;
using DebateLeague.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DebateLeague.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class GroupController : ControllerBase
{
    private readonly IGroupService _groupService;

    public GroupController(IGroupService groupService)
    {
        _groupService = groupService;
    }

    [HttpGet]
    [Authorize]
    public async Task<IActionResult> GetAllGroups()
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized(new { message = "Invalid token" });

        var groups = await _groupService.GetUserGroupsAsync(userId);
        return Ok(groups);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetGroupById(int id)
    {
        var group = await _groupService.GetGroupByIdAsync(id);
        
        if (group == null)
            return NotFound(new { message = "Group not found" });

        return Ok(group);
    }
    
    [HttpPost]
    [Authorize]
    public async Task<IActionResult> CreateGroup([FromBody] GroupCreateDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized(new { message = "Invalid token" });

        // Override the OwnerId with the authenticated user's ID
        dto.OwnerId = userId;

        var group = await _groupService.CreateGroupAsync(dto);
        
        if (group == null)
            return BadRequest(new { message = "Failed to create group" });

        return CreatedAtAction(nameof(GetGroupById), new { id = group.Id }, group);
    }

    [HttpPut("{id}")]
    [Authorize]
    public async Task<IActionResult> UpdateGroup(int id, [FromBody] GroupUpdateDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized(new { message = "Invalid token" });

        var group = await _groupService.UpdateGroupAsync(id, dto, userId);
        
        if (group == null)
            return NotFound(new { message = "Group not found or you don't have permission" });

        return Ok(group);
    }

    [HttpDelete("{id}")]
    [Authorize]
    public async Task<IActionResult> DeleteGroup(int id)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized(new { message = "Invalid token" });

        var result = await _groupService.DeleteGroupAsync(id, userId);
        
        if (!result)
            return NotFound(new { message = "Group not found or you don't have permission" });

        return NoContent();
    }

    [HttpPost("{groupId}/join")]
    [Authorize]
    public async Task<IActionResult> JoinGroup(int groupId)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized(new { message = "Invalid token" });

        var result = await _groupService.JoinGroupAsync(groupId, userId);
        
        if (!result)
            return BadRequest(new { message = "Failed to join group. You may already be a member or the group doesn't exist" });

        return Ok(new { message = "Successfully joined group" });
    }

    [HttpPost("{groupId}/leave")]
    [Authorize]
    public async Task<IActionResult> LeaveGroup(int groupId)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized(new { message = "Invalid token" });

        var result = await _groupService.LeaveGroupAsync(groupId, userId);
        
        if (!result)
            return BadRequest(new { message = "Failed to leave group. You may not be a member or you're the owner" });

        return Ok(new { message = "Successfully left group" });
    }

    [HttpGet("{groupId}/members")]
    public async Task<IActionResult> GetGroupMembers(int groupId)
    {
        var members = await _groupService.GetGroupMembersAsync(groupId);
        return Ok(members);
    }

    [HttpDelete("{groupId}/members/{userId}")]
    [Authorize]
    public async Task<IActionResult> RemoveMember(int groupId, string userId)
    {
        var requesterId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(requesterId))
            return Unauthorized(new { message = "Invalid token" });

        var result = await _groupService.RemoveMemberAsync(groupId, userId, requesterId);

        if (!result)
            return BadRequest(new { message = "Failed to remove member. You may not have permission" });

        return NoContent();
    }

    [HttpPost("{groupId}/invite")]
    [Authorize]
    public async Task<IActionResult> InviteMember(int groupId, [FromBody] InviteMemberRequest request)
    {
        var requesterId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(requesterId))
            return Unauthorized(new { message = "Invalid token" });

        var result = await _groupService.InviteMemberAsync(groupId, request.UserEmail, requesterId);

        if (!result)
            return BadRequest(new { message = "Failed to invite member. User may not exist, already be a member, or you may not have permission" });

        return Ok(new { message = "Member invited successfully" });
    }
}

public class InviteMemberRequest
{
    public string UserEmail { get; set; } = string.Empty;
}