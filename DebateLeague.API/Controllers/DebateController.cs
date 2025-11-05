using DebateLeague.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace DebateLeague.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DebateController : ControllerBase
{
    private readonly IDebateService _debateService;

    public DebateController(IDebateService debateService)
    {
        _debateService = debateService;
    }

    [HttpGet("active")]
    public async Task<IActionResult> GetActiveDebates()
    {
        var debates = await _debateService.GetActiveDebatesAsync();
        return Ok(debates);
    }
}