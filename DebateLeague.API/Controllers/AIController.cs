using DebateLeague.API.Contracts;
using DebateLeague.Application.DTOs.Evaluation;
using DebateLeague.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DebateLeague.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AIController : ControllerBase
{
    private readonly IDebateEvaluationService _evaluationService;
    private readonly ICurrentUser _currentUser;

    public AIController(IDebateEvaluationService evaluationService, ICurrentUser currentUser)
    {
        _currentUser = currentUser;
        _evaluationService = evaluationService;
    }

    /// <summary>
    /// Owner-only "evaluate now". Queues the debate for the evaluation worker and returns
    /// 202 Accepted; clients get the "DebateEvaluated" SignalR event (or poll GET /api/Debate/{id})
    /// when results are ready. Calling it again never re-scores an evaluated debate.
    /// </summary>
    [HttpPost("evaluate/{debateId}")]
    [Authorize]
    [ProducesResponseType<EvaluationQueuedResponse>(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> EvaluateDebate(int debateId)
    {
        var userId = _currentUser.UserId;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized(new { message = "Invalid token" });

        var result = await _evaluationService.RequestEvaluationAsync(debateId, userId);

        return result switch
        {
            EvaluationRequestResult.Queued =>
                Accepted(new EvaluationQueuedResponse("Debate queued for evaluation", debateId)),
            EvaluationRequestResult.NotFound =>
                NotFound(new { message = "Debate not found" }),
            EvaluationRequestResult.Forbidden =>
                StatusCode(StatusCodes.Status403Forbidden, new { message = "Only the group owner can request an evaluation" }),
            EvaluationRequestResult.AlreadyEvaluated =>
                Conflict(new { message = "Debate has already been evaluated" }),
            _ =>
                Conflict(new { message = "Debate cannot be evaluated yet: it must be active and have at least one argument" })
        };
    }

    [HttpGet("individual/{debateId}/{userId}")]
    [Authorize]
    [ProducesResponseType<IndividualEvaluationReadDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetIndividualEvaluation(int debateId, string userId)
    {
        var evaluation = await _evaluationService.GetIndividualEvaluationAsync(debateId, userId);
        
        if (evaluation == null)
            return NotFound(new { message = "Evaluation not found" });

        return Ok(evaluation);
    }
}