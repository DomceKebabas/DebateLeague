using System.Security.Claims;
using DebateLeague.Application.DTOs.Message;
using DebateLeague.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using DebateLeague.API.Hubs;

namespace DebateLeague.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MessageController : ControllerBase
{
    private readonly IMessageService _messageService;
    private readonly IHubContext<DebateHub> _hubContext;

    public MessageController(IMessageService messageService, IHubContext<DebateHub> hubContext)
    {
        _messageService = messageService;
        _hubContext = hubContext;
    }

    [HttpGet("group/{groupId}")]
    [Authorize]
    public async Task<IActionResult> GetGroupMessages(int groupId, [FromQuery] int skip = 0, [FromQuery] int take = 50)
    {
        var messages = await _messageService.GetGroupMessagesAsync(groupId, skip, take);
        return Ok(messages);
    }

    [HttpGet("debate/{debateRoundId}")]
    [Authorize]
    public async Task<IActionResult> GetDebateMessages(int debateRoundId, [FromQuery] int skip = 0, [FromQuery] int take = 50)
    {
        var messages = await _messageService.GetDebateMessagesAsync(debateRoundId, skip, take);
        return Ok(messages);
    }

    [HttpGet("{id}")]
    [Authorize]
    public async Task<IActionResult> GetMessageById(int id)
    {
        var message = await _messageService.GetMessageByIdAsync(id);
        
        if (message == null)
            return NotFound(new { message = "Message not found" });

        return Ok(message);
    }

    [HttpPost]
    [Authorize]
    public async Task<IActionResult> CreateMessage([FromBody] MessageCreateDto dto)
    {
        try
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId))
                return Unauthorized(new { message = "Invalid token" });

            dto.UserId = userId;

            var message = await _messageService.CreateMessageAsync(dto);

            if (message == null)
                return BadRequest(new { message = "Failed to create message. Group, user, or debate may not exist, or debate doesn't belong to the group" });

            // Broadcast message to SignalR group
            try
            {
                await _hubContext.Clients.Group(dto.GroupId.ToString())
                    .SendAsync("ReceiveMessage", message);
                Console.WriteLine($"Message broadcast to group {dto.GroupId}: {message.Content}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to broadcast message: {ex.Message}");
            }

            return CreatedAtAction(nameof(GetMessageById), new { id = message.Id }, message);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error creating message: {ex.Message}");
            Console.WriteLine($"Stack trace: {ex.StackTrace}");
            return StatusCode(500, new { message = "An error occurred while creating the message", error = ex.Message });
        }
    }

    [HttpDelete("{id}")]
    [Authorize]
    public async Task<IActionResult> DeleteMessage(int id)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized(new { message = "Invalid token" });

        var result = await _messageService.DeleteMessageAsync(id, userId);
        
        if (!result)
            return NotFound(new { message = "Message not found or you don't have permission" });

        return NoContent();
    }
}