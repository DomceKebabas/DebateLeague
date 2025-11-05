using DebateLeague.Application.DTOs.Group;
using DebateLeague.Application.Interfaces;
using DebateLeague.Application.Services;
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
    public async Task<IActionResult> GetAllGroups()
    {
        var groups = await _groupService.GetAllGroupsAsync();
        return Ok(groups);
    }
    
    [HttpPost]
    public async Task<IActionResult> CreateGroup([FromBody] GroupCreateDto dto)
    {
        var group = await _groupService.CreateGroupAsync(dto);
        
        if (group == null)
        {
            return BadRequest("Owner not found");
        }

        return CreatedAtAction(nameof(GetAllGroups), new { id = group.Id }, group);
    }
    
}