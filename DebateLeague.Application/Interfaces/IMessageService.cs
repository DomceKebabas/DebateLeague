
using DebateLeague.Application.DTOs.Message;

namespace DebateLeague.Application.Interfaces;

public interface IMessageService
{
    Task<MessageReadDto?> CreateMessageAsync(MessageCreateDto dto);
    Task<List<MessageReadDto>> GetGroupMessagesAsync(int groupId, int skip = 0, int take = 50);
    Task<List<MessageReadDto>> GetDebateMessagesAsync(int debateRoundId, int skip = 0, int take = 50);
    Task<MessageReadDto?> GetMessageByIdAsync(int id);
    Task<bool> DeleteMessageAsync(int id, string userId);
}