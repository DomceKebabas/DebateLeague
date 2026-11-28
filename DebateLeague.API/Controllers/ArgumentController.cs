using DebateLeague.API.Contracts;
using DebateLeague.Application.DTOs.Argument;
using DebateLeague.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DebateLeague.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ArgumentController : ControllerBase
{
    private readonly IArgumentService _argumentService;
    private readonly ICurrentUser _currentUser;

    public ArgumentController(IArgumentService argumentService, ICurrentUser currentUser)
    {
        _currentUser = currentUser;
        _argumentService = argumentService;
    }

    [HttpPost]
    [Authorize]
    [ProducesResponseType<ArgumentReadDto>(StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateArgument([FromBody] ArgumentCreateDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = _currentUser.UserId;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized(new { message = "Invalid token" });

        dto.UserId = userId;

        var argument = await _argumentService.CreateArgumentAsync(dto);
        
        if (argument == null)
            return BadRequest(new { message = "Failed to create argument. Debate may not exist or not be active" });

        return CreatedAtAction(nameof(GetArgumentById), new { id = argument.Id }, argument);
    }

    [HttpGet("{id}")]
    [Authorize]
    [ProducesResponseType<ArgumentReadDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetArgumentById(int id)
    {
        var argument = await _argumentService.GetArgumentByIdAsync(id);
        
        if (argument == null)
            return NotFound(new { message = "Argument not found" });

        return Ok(argument);
    }

    [HttpPut("{id}")]
    [Authorize]
    [ProducesResponseType<ArgumentReadDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateArgument(int id, [FromBody] ArgumentUpdateDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = _currentUser.UserId;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized(new { message = "Invalid token" });

        var argument = await _argumentService.UpdateArgumentAsync(id, userId, dto);
        
        if (argument == null)
            return NotFound(new { message = "Argument not found or you don't have permission" });

        return Ok(argument);
    }

    [HttpDelete("{id}")]
    [Authorize]
    public async Task<IActionResult> DeleteArgument(int id)
    {
        var userId = _currentUser.UserId;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized(new { message = "Invalid token" });

        var result = await _argumentService.DeleteArgumentAsync(id, userId);
        
        if (!result)
            return NotFound(new { message = "Argument not found or you don't have permission" });

        return NoContent();
    }
}