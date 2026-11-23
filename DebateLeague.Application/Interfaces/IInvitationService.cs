using DebateLeague.Application.DTOs.Invitation;

namespace DebateLeague.Application.Interfaces;

public interface IInvitationService
{
    Task<InvitationReadDto?> CreateInvitationAsync(int groupId, string createdById);
    /// <summary>Owner-only: lists a group's invitations (throws ForbiddenException for anyone else).</summary>
    Task<List<InvitationReadDto>> GetGroupInvitationsAsync(int groupId);
    /// <summary>Pending (unused, unexpired) invitations addressed to this user by username.</summary>
    Task<List<InvitationReadDto>> GetMyInvitationsAsync(string userId);
    Task<bool> AcceptInvitationAsync(string code, string userId);
    Task<bool> RevokeInvitationAsync(string code, string userId);
    Task<bool> InviteByUsernameAsync(int groupId, string username, string invitedById);
}