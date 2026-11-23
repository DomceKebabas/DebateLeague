using DebateLeague.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DebateLeague.API.Controllers;

/// <summary>Rule violations are thrown as domain exceptions and mapped by <c>ApiExceptionHandler</c>.</summary>
[ApiController]
[Route("api/[controller]")]
public class TurnController : ControllerBase
{
    private readonly ITurnService _turnService;
    private readonly ICurrentUser _currentUser;

    public TurnController(ITurnService turnService, ICurrentUser currentUser)
    {
        _currentUser = currentUser;
        _turnService = turnService;
    }

    [HttpPost("debate/{debateId}/initialize")]
    [Authorize]
    public async Task<IActionResult> InitializeFirstTurn(int debateId)
    {
        var turn = await _turnService.InitializeFirstTurnAsync(debateId);

        if (turn == null)
            return BadRequest(new { message = "Failed to initialize turns. Check if team exists."});

        return Ok(turn);
    }

    [HttpGet("debate/{debateId}/current")]
    [Authorize]
    public async Task<IActionResult> GetCurrentTurn(int debateId)
    {
        var turn = await _turnService.GetCurrentTurnAsync(debateId);

        if (turn == null)
            return NotFound(new { message = "No active turn found"});

        return Ok(turn);
    }

    [HttpGet("debate/{debateId}/history")]
    [Authorize]
    public async Task<IActionResult> GetTurnHistory(int debateId)
    {
        var turns = await _turnService.GetTurnHistoryAsync(debateId);

        return Ok(turns);
    }

    [HttpGet("debate/{debateId}/is-my-turn")]
    [Authorize]
    public async Task<IActionResult> IsMyTurn(int debateId)
    {
        var userId = _currentUser.UserId;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var isMyTurn = await _turnService.IsUsersTurnAsync(debateId, userId);
        return Ok(new { isYourTurn = isMyTurn });
    }

    [HttpPost("{turnId}/complete")]
    [Authorize]
    public async Task<IActionResult> CompleteTurn(int turnId)
    {
        if (!await _turnService.CompleteTurnAsync(turnId))
            return BadRequest(new { message = "Failed to complete turn"});

        return Ok(new { message = "Turn completed successfully" });
    }

    [HttpPost("{turnId}/skip")]
    [Authorize]
    public async Task<IActionResult> SkipTurn(int turnId)
    {
        if (!await _turnService.SkipTurnAsync(turnId))
            return BadRequest(new { message = "Failed to skip turn"});

        return Ok(new { message = "Skipped turn, moved to the back of the line" });
    }
}
