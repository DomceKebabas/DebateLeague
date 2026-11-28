using DebateLeague.API.Contracts;
using DebateLeague.Application.DTOs.Message;
using DebateLeague.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DebateLeague.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MessageController : ControllerBase
{
    private readonly IMessageService _messageService;
    private readonly IDebateNotifier _notifier;
    private readonly ICurrentUser _currentUser;
    private readonly ILogger<MessageController> _logger;

    public MessageController(
        IMessageService messageService,
        IDebateNotifier notifier,
        ICurrentUser currentUser,
        ILogger<MessageController> logger)
    {
        _currentUser = currentUser;
        _messageService = messageService;
        _notifier = notifier;
        _logger = logger;
    }

    [HttpGet("group/{groupId}")]
    [Authorize]
    [ProducesResponseType<List<MessageReadDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetGroupMessages(int groupId, [FromQuery] int skip = 0, [FromQuery] int take = 50)
    {
        return Ok(await _messageService.GetGroupMessagesAsync(groupId, skip, take));
    }

    [HttpGet("debate/{debateRoundId}")]
    [Authorize]
    [ProducesResponseType<List<MessageReadDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDebateMessages(int debateRoundId, [FromQuery] int skip = 0, [FromQuery] int take = 50)
    {
        return Ok(await _messageService.GetDebateMessagesAsync(debateRoundId, skip, take));
    }

    [HttpGet("{id}")]
    [Authorize]
    [ProducesResponseType<MessageReadDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMessageById(int id)
    {
        var message = await _messageService.GetMessageByIdAsync(id);

        if (message == null)
            return NotFound(new { message = "Message not found" });

        return Ok(message);
    }

    [HttpPost]
    [Authorize]
    [ProducesResponseType<MessageReadDto>(StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateMessage([FromBody] MessageCreateDto dto)
    {
        var userId = _currentUser.UserId;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized(new { message = "Invalid token" });

        dto.UserId = userId;

        var message = await _messageService.CreateMessageAsync(dto);

        if (message == null)
            return BadRequest(new { message = "Failed to create message. The group or debate may not exist, or the debate is not part of the group" });

        try
        {
            await _notifier.MessageCreatedAsync(dto.GroupId, message);
        }
        catch (Exception ex)
        {
            // The message is saved; clients can still fetch it.
            _logger.LogWarning(ex, "Failed to broadcast message {MessageId} to group {GroupId}", message.Id, dto.GroupId);
        }

        return CreatedAtAction(nameof(GetMessageById), new { id = message.Id }, message);
    }

    [HttpDelete("{id}")]
    [Authorize]
    public async Task<IActionResult> DeleteMessage(int id)
    {
        var userId = _currentUser.UserId;
        if (string.IsNullOrEmpty(userId))
            return Unauthorized(new { message = "Invalid token" });

        var result = await _messageService.DeleteMessageAsync(id, userId);

        if (!result)
            return NotFound(new { message = "Message not found or you do not have permission" });

        return NoContent();
    }
}
