using System.Security.Claims;
using DebateLeague.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DebateLeague.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AIController : ControllerBase
{
    private readonly IAIService _aiService;

    public AIController(IAIService aiService)
    {
        _aiService = aiService;
    }

    [HttpPost("evaluate/{debateId}")]
    [Authorize]
    public async Task<IActionResult> EvaluateDebate(int debateId)
    {
        try
        {
            var result = await _aiService.EvaluateDebateAsync(debateId);
            
            if (result == null)
                return BadRequest(new { message = "Failed to evaluate debate" });

            // Also evaluate individuals
            await _aiService.EvaluateIndividualsAsync(debateId);

            return Ok(result);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = $"Evaluation failed: {ex.Message}" });
        }
    }

    [HttpGet("individual/{debateId}/{userId}")]
    [Authorize]
    public async Task<IActionResult> GetIndividualEvaluation(int debateId, string userId)
    {
        var evaluation = await _aiService.GetIndividualEvaluationAsync(debateId, userId);
        
        if (evaluation == null)
            return NotFound(new { message = "Evaluation not found" });

        return Ok(evaluation);
    }
}