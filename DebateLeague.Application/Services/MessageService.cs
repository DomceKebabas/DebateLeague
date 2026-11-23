using DebateLeague.Application.DTOs.Message;
using DebateLeague.Application.Interfaces;
using DebateLeague.Domain.Entities;
using DebateLeague.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DebateLeague.Application.Services;

public class MessageService : IMessageService
{
    private const int MaxPageSize = 100;

    private readonly IAppDbContext _context;
    private readonly ICurrentUser _currentUser;
    private readonly TimeProvider _time;
    private readonly ILogger<MessageService> _logger;

    public MessageService(IAppDbContext context, ICurrentUser currentUser, TimeProvider time, ILogger<MessageService> logger)
    {
        _logger = logger;
        _context = context;
        _currentUser = currentUser;
        _time = time;
    }

    /// <summary>Group chat is for the group's members only (the owner is a member too).</summary>
    private async Task EnsureMemberAsync(int groupId, string? userId)
    {
        if (!await _context.Groups.AnyAsync(g => g.Id == groupId))
            throw new NotFoundException("Group not found");

        var isMember = userId != null &&
            await _context.GroupMembers.AnyAsync(m => m.GroupId == groupId && m.UserId == userId);
        if (!isMember)
            throw new ForbiddenException("You are not a member of this group.");
    }

    private static (int Skip, int Take) ClampPage(int skip, int take) =>
        (Math.Max(0, skip), Math.Clamp(take, 1, MaxPageSize));

    public async Task<MessageReadDto?> CreateMessageAsync(MessageCreateDto dto)
    {
        try
        {
            var group = await _context.Groups.FindAsync(dto.GroupId);
            if (group == null)
            {
                _logger.LogInformation("Message rejected: group {GroupId} not found", dto.GroupId);
                return null;
            }

            await EnsureMemberAsync(dto.GroupId, dto.UserId);

            var user = await _context.Users.FindAsync(dto.UserId);
            if (user == null)
            {
                _logger.LogInformation("Message rejected: user {UserId} not found", dto.UserId);
                return null;
            }

            // If DebateRoundId is provided, verify it exists and belongs to the group
            if (dto.DebateRoundId.HasValue)
            {
                var debate = await _context.DebateRounds.FindAsync(dto.DebateRoundId.Value);
                if (debate == null)
                {
                    _logger.LogInformation("Message rejected: debate {DebateId} not found", dto.DebateRoundId.Value);
                    return null;
                }
                if (debate.GroupId != dto.GroupId)
                {
                    _logger.LogInformation("Message rejected: debate {DebateId} is not part of group {GroupId}", dto.DebateRoundId.Value, dto.GroupId);
                    return null;
                }
            }

            var message = new Message
            {
                GroupId = dto.GroupId,
                DebateRoundId = dto.DebateRoundId,
                UserId = dto.UserId,
                Content = dto.Content,
                SentAt = _time.GetUtcNow().UtcDateTime
            };

            _context.Messages.Add(message);
            await _context.SaveChangesAsync();

            return new MessageReadDto
            {
                Id = message.Id,
                GroupId = message.GroupId,
                DebateRoundId = message.DebateRoundId,
                GroupName = group.Name,
                UserId = message.UserId,
                Username = user.Username,
                Content = message.Content,
                SentAt = message.SentAt
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Creating a message in group {GroupId} failed", dto.GroupId);
            throw;
        }
    }

    public async Task<List<MessageReadDto>> GetGroupMessagesAsync(int groupId, int skip = 0, int take = 50)
    {
        await EnsureMemberAsync(groupId, _currentUser.UserId);
        (skip, take) = ClampPage(skip, take);

        // Page 0 is the NEWEST messages. skip counts back from the newest; each page is returned
        // oldest-to-newest so the chat can render it as is.
        var messages = await _context.Messages
            .Include(m => m.User)
            .Include(m => m.Group)
            .Where(m => m.GroupId == groupId)
            .OrderByDescending(m => m.SentAt).ThenByDescending(m => m.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync();
        messages.Reverse();

        return messages
            .Select(m => new MessageReadDto
            {
                Id = m.Id,
                GroupId = m.GroupId,
                DebateRoundId = m.DebateRoundId,
                GroupName = m.Group.Name,
                UserId = m.UserId,
                Username = m.User.Username,
                Content = m.Content,
                SentAt = m.SentAt
            }).ToList();
    }

    public async Task<List<MessageReadDto>> GetDebateMessagesAsync(int debateRoundId, int skip = 0, int take = 50)
    {
        var debateGroupId = await _context.DebateRounds
            .Where(d => d.Id == debateRoundId)
            .Select(d => (int?)d.GroupId)
            .FirstOrDefaultAsync();
        if (debateGroupId == null)
            throw new NotFoundException("Debate not found");
        await EnsureMemberAsync(debateGroupId.Value, _currentUser.UserId);
        (skip, take) = ClampPage(skip, take);

        // Newest page first, returned oldest-to-newest (same as the group chat).
        var messages = await _context.Messages
            .Include(m => m.User)
            .Include(m => m.Group)
            .Where(m => m.DebateRoundId == debateRoundId)
            .OrderByDescending(m => m.SentAt).ThenByDescending(m => m.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync();
        messages.Reverse();

        return messages
            .Select(m => new MessageReadDto
            {
                Id = m.Id,
                GroupId = m.GroupId,
                DebateRoundId = m.DebateRoundId,
                GroupName = m.Group.Name,
                UserId = m.UserId,
                Username = m.User.Username,
                Content = m.Content,
                SentAt = m.SentAt
            }).ToList();
    }

    public async Task<MessageReadDto?> GetMessageByIdAsync(int id)
    {
        var message = await _context.Messages
            .Include(m => m.User)
            .Include(m => m.Group)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (message == null)
            return null;

        await EnsureMemberAsync(message.GroupId, _currentUser.UserId);

        return new MessageReadDto
        {
            Id = message.Id,
            GroupId = message.GroupId,
            DebateRoundId = message.DebateRoundId,
            GroupName = message.Group.Name,
            UserId = message.UserId,
            Username = message.User.Username,
            Content = message.Content,
            SentAt = message.SentAt
        };
    }

    public async Task<bool> DeleteMessageAsync(int id, string userId)
    {
        var message = await _context.Messages.FindAsync(id);

        if (message == null || message.UserId != userId)
            return false;

        _context.Messages.Remove(message);
        await _context.SaveChangesAsync();
        return true;
    }
}