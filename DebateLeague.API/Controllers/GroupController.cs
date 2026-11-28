using DebateLeague.API.Contracts;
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
    private readonly ICurrentUser _currentUser;

    public GroupController(IGroupService groupService, ICurrentUser currentUser)
    {
        _currentUser = currentUser;
        _groupService = groupService;
    }

    [HttpGet]
    [Authorize]
    [ProducesResponseType<List<GroupReadDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllGroups()
    {
        var userId = _currentUser.UserId;
        var groups = await _groupService.GetAllGroupsAsync(userId);
        return Ok(groups);
    }

    [HttpGet("{id}")]
    [Authorize]
    [ProducesResponseType<GroupReadDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetGroupById(int id)
    {
        var group = await _groupService.GetGroupByIdAsync(id, _currentUser.UserId);
        
        if (group == null)
            return NotFound(new { message = "Group not found" });

        return Ok(group);
    }
    
    [HttpPost]
    [Authorize]
    [ProducesResponseType<GroupReadDto>(StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateGroup([FromBody] GroupCreateDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = _currentUser.UserId;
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
    [ProducesResponseType<GroupReadDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateGroup(int id, [FromBody] GroupUpdateDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = _currentUser.UserId;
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
        var userId = _currentUser.UserId;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized(new { message = "Invalid token" });

        var result = await _groupService.DeleteGroupAsync(id, userId);
        
        if (!result)
            return NotFound(new { message = "Group not found or you don't have permission" });

        return NoContent();
    }

    // POST /api/Group/{id}/join was removed in Phase 3: it let anyone join any group.
    // Membership now comes only from an invitation (POST /api/Invitation/{code}/accept).

    [HttpPost("{groupId}/leave")]
    [Authorize]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> LeaveGroup(int groupId)
    {
        var userId = _currentUser.UserId;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized(new { message = "Invalid token" });

        var result = await _groupService.LeaveGroupAsync(groupId, userId);
        
        if (!result)
            return BadRequest(new { message = "Failed to leave group. You may not be a member or you're the owner" });

        return Ok(new MessageResponse("Successfully left group"));
    }

    [HttpGet("{groupId}/members")]
    [Authorize]
    [ProducesResponseType<List<GroupMemberReadDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetGroupMembers(int groupId)
    {
        var members = await _groupService.GetGroupMembersAsync(groupId);
        return Ok(members);
    }

    [HttpDelete("{groupId}/members/{userId}")]
    [Authorize]
    public async Task<IActionResult> RemoveMember(int groupId, string userId)
    {
        var requesterId = _currentUser.UserId;
        if (string.IsNullOrEmpty(requesterId))
            return Unauthorized(new { message = "Invalid token" });

        var result = await _groupService.RemoveMemberAsync(groupId, userId, requesterId);
        
        if (!result)
            return BadRequest(new { message = "Failed to remove member. You may not have permission" });

        return NoContent();
    }
}