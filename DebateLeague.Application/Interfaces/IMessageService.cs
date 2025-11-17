using DebateLeague.Application.Data;
using DebateLeague.Application.DTOs.Message;
using DebateLeague.Application.Interfaces;
using DebateLeague.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DebateLeague.Application.Services;

public interface IMessageService
{
    Task<MessageReadDto?> CreateMessageAsync(MessageCreateDto dto);
    Task<List<MessageReadDto>> GetGroupMessagesAsync(int groupId, int skip = 0, int take = 50);
    Task<List<MessageReadDto>> GetDebateMessagesAsync(int debateRoundId, int skip = 0, int take = 50);
    Task<MessageReadDto?> GetMessageByIdAsync(int id);
    Task<bool> DeleteMessageAsync(int id, string userId);
}