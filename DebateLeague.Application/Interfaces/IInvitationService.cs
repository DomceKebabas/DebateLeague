using DebateLeague.Application.DTOs.Invitation;

namespace DebateLeague.Application.Interfaces;

public interface IInvitationService
{
    Task<InvitationReadDto?> CreateInvitationAsync(int groupId, string createdById);
    Task<List<InvitationReadDto>> GetGroupInvitationsAsync(int groupId);
    Task<bool> AcceptInvitationAsync(string code, string userId);
    Task<bool> RevokeInvitationAsync(string code, string userId);
    Task<bool> InviteByUsernameAsync(int groupId, string username, string invitedById);
}