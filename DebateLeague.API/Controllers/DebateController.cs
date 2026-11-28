using DebateLeague.API.Contracts;
using DebateLeague.Application.DTOs.AIResult;
using DebateLeague.Application.DTOs.Argument;
using DebateLeague.Application.DTOs.Vote;
using DebateLeague.Application.DTOs.DebateRound;
using DebateLeague.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DebateLeague.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DebateController : ControllerBase
{
    private readonly IDebateService _debateService;
    private readonly ICurrentUser _currentUser;

    public DebateController(IDebateService debateService, ICurrentUser currentUser)
    {
        _currentUser = currentUser;
        _debateService = debateService;
    }

    [HttpGet("active")]
    [Authorize]
    [ProducesResponseType<List<DebateRoundReadDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetActiveDebates([FromQuery] int? groupId)
    {
        var debates = await _debateService.GetActiveDebatesAsync(groupId);
        return Ok(debates);
    }

    [HttpGet("{id}")]
    [Authorize]
    [ProducesResponseType<DebateRoundReadDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDebateById(int id)
    {
        var debate = await _debateService.GetDebateByIdAsync(id);
        
        if (debate == null)
            return NotFound(new { message = "Debate not found" });

        return Ok(debate);
    }

    [HttpPost]
    [Authorize]
    [ProducesResponseType<DebateRoundReadDto>(StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateDebate([FromBody] DebateRoundCreateDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = _currentUser.UserId;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized(new { message = "Invalid token" });

        var debate = await _debateService.CreateDebateAsync(dto);
        
        if (debate == null)
            return BadRequest(new { message = "Failed to create debate. Group may not exist" });

        return CreatedAtAction(nameof(GetDebateById), new { id = debate.Id }, debate);
    }

    [HttpPut("{id}")]
    [Authorize]
    [ProducesResponseType<DebateRoundReadDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateDebate(int id, [FromBody] DebateRoundUpdateDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = _currentUser.UserId;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized(new { message = "Invalid token" });

        var debate = await _debateService.UpdateDebateAsync(id, dto, userId);

        if (debate == null)
            return NotFound(new { message = "Debate not found or you don't have permission" });

        return Ok(debate);
    }

    [HttpDelete("{id}")]
    [Authorize]
    public async Task<IActionResult> DeleteDebate(int id)
    {
        var userId = _currentUser.UserId;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized(new { message = "Invalid token" });

        var result = await _debateService.DeleteDebateAsync(id, userId);
        
        if (!result)
            return NotFound(new { message = "Debate not found or you don't have permission" });

        return NoContent();
    }

    [HttpPost("{debateId}/vote")]
    [Authorize]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> VoteOnDebate(int debateId, [FromBody] VoteRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = _currentUser.UserId;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized(new { message = "Invalid token" });

        // Override userId with authenticated user
        request.UserId = userId;

        var result = await _debateService.VoteOnDebateAsync(debateId, request.UserId, request.IsPro);
        
        if (!result)
            return BadRequest(new { message = "Failed to vote. You may have already voted or debate is not active" });

        return Ok(new MessageResponse("Vote recorded successfully"));
    }

    [HttpGet("{debateId}/arguments")]
    [Authorize]
    [ProducesResponseType<List<ArgumentReadDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDebateArguments(int debateId)
    {
        var arguments = await _debateService.GetDebateArgumentsAsync(debateId);
        return Ok(arguments);
    }

    [HttpGet("{debateId}/result")]
    [Authorize]
    [ProducesResponseType<AIResultReadDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDebateResult(int debateId)
    {
        var result = await _debateService.GetDebateResultAsync(debateId);
        
        if (result == null)
            return NotFound(new { message = "Result not found. Debate may not be evaluated yet" });

        return Ok(result);
    }
    
    [HttpGet("{debateId}/votes")]
    [Authorize]
    [ProducesResponseType<List<VoteReadDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDebateVotes(int debateId)
    {
        var votes = await _debateService.GetDebateVotesAsync(debateId);
        return Ok(votes);
    }
}

public class VoteRequest
{
    public string UserId { get; set; } = string.Empty;
    public bool IsPro { get; set; }
}