
using DebateLeague.Application.DTOs.Invitation;
using DebateLeague.Application.Interfaces;
using DebateLeague.Domain.Entities;
using DebateLeague.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace DebateLeague.Application.Services;

public class InvitationService : IInvitationService
{
    private readonly IAppDbContext _context;
    private readonly IGroupService _groupService;
    private const int EXPIRATION_DAYS = 7;
    private readonly ICurrentUser _currentUser;
    private readonly TimeProvider _time;

    public InvitationService(IAppDbContext context, IGroupService groupService, ICurrentUser currentUser, TimeProvider time)
    {
        _context = context;
        _groupService = groupService;
        _currentUser = currentUser;
        _time = time;
    }

    private DateTime Now => _time.GetUtcNow().UtcDateTime;
    
    public async Task<InvitationReadDto?> CreateInvitationAsync(int groupId, string createdById)
    {
        var group = await _context.Groups.FindAsync(groupId);
        if (group == null)
            return null;
        
        if(group.OwnerId != createdById)
            return null;
        
        var code = GenerateInviteCode();
        
        var invitation = new Invitation
        {
            GroupId = groupId,
            Code = code,
            CreatedById = createdById,
            CreatedAt = Now,
            ExpiresAt = Now.AddDays(EXPIRATION_DAYS)
        };
        
        await _context.Invitations.AddAsync(invitation);
        await _context.SaveChangesAsync();

        return await GetInvitationDtoAsync(invitation);
    }

    public async Task<List<InvitationReadDto>> GetGroupInvitationsAsync(int groupId)
    {
       // Invitation codes are credentials: only the group's owner may list them.
       var ownerId = await _context.Groups
           .Where(g => g.Id == groupId)
           .Select(g => g.OwnerId)
           .FirstOrDefaultAsync();
       if (ownerId == null)
           throw new NotFoundException("Group not found");
       if (ownerId != _currentUser.UserId)
           throw new ForbiddenException("Only the group owner can see its invitations.");

       var invitations = await _context.Invitations
           .Include(i => i.Group)
           .Include(i => i.CreatedBy)
           .Where(i => i.GroupId == groupId)
           .OrderByDescending(i => i.CreatedAt)
           .ToListAsync();
       
       var dtos = new List<InvitationReadDto>();
       foreach (var invitation in invitations)
       {
           var dto = await GetInvitationDtoAsync(invitation);
           if (dto != null)
               dtos.Add(dto);
       }

       return dtos;
    }

    public async Task<List<InvitationReadDto>> GetMyInvitationsAsync(string userId)
    {
        var now = Now;
        var invitations = await _context.Invitations
            .Include(i => i.Group)
            .Include(i => i.CreatedBy)
            .Where(i => i.InvitedUserId == userId && !i.IsUsed && i.ExpiresAt > now)
            .OrderByDescending(i => i.CreatedAt)
            .ToListAsync();

        var dtos = new List<InvitationReadDto>();
        foreach (var invitation in invitations)
        {
            var dto = await GetInvitationDtoAsync(invitation);
            if (dto != null)
                dtos.Add(dto);
        }

        return dtos;
    }

    public async Task<bool> AcceptInvitationAsync(string code, string userId)
    {
        var invitation = await _context.Invitations
            .Include(i => i.Group)
            .FirstOrDefaultAsync(i => i.Code == code);
        
        if (invitation == null)
            return false;
        
        if (Now > invitation.ExpiresAt)
            return false;
        
        if (invitation.IsUsed)
            return false;

        // An invite-by-username belongs to that user alone.
        if (invitation.InvitedUserId != null && invitation.InvitedUserId != userId)
            throw new ForbiddenException("This invitation was issued to another user.");
        
        var success = await _groupService.JoinGroupAsync(invitation.GroupId, userId);

        if (!success)
            return false;
        
        invitation.IsUsed = true;
        invitation.UsedAt = Now;
        invitation.UsedById = userId;
        
        await _context.SaveChangesAsync();

        return true;
    }

    public async Task<bool> RevokeInvitationAsync(string code, string userId)
    {
        var invitation = await _context.Invitations
            .Include(i => i.Group)
            .FirstOrDefaultAsync(i => i.Code == code);

        if (invitation == null)
            return false;
        
        if (invitation.Group.OwnerId != userId)
            return false;

        _context.Invitations.Remove(invitation);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> InviteByUsernameAsync(int groupId, string username, string invitedById)
    {
        var group = await _context.Groups.FindAsync(groupId);
        if (group == null)
            return false;
        
        if (group.OwnerId != invitedById)
            return false;
        
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == username);
        if (user == null)
            return false;

        var alreadyMember = await _context.GroupMembers
            .AnyAsync(m => m.GroupId == groupId && m.UserId == user.Id);
        if (alreadyMember)
            return false;

        // Decision D7: the user is not added directly. They get a pending invitation to accept.
        // Inviting the same user twice just keeps the existing pending invitation.
        var now = Now;
        var pending = await _context.Invitations.AnyAsync(i =>
            i.GroupId == groupId && i.InvitedUserId == user.Id && !i.IsUsed && i.ExpiresAt > now);
        if (pending)
            return true;

        _context.Invitations.Add(new Invitation
        {
            GroupId = groupId,
            Code = GenerateInviteCode(),
            CreatedById = invitedById,
            InvitedUserId = user.Id,
            CreatedAt = now,
            ExpiresAt = now.AddDays(EXPIRATION_DAYS)
        });
        await _context.SaveChangesAsync();
        return true;
    }
    
    private async Task<InvitationReadDto?> GetInvitationDtoAsync(Invitation invitation)
    {
        var group = await _context.Groups.FindAsync(invitation.GroupId);
        var creator = await _context.Users.FindAsync(invitation.CreatedById);

        if (group == null || creator == null)
            return null;

        return new InvitationReadDto
        {
            Id = invitation.Id,
            GroupId = invitation.GroupId,
            GroupName = group.Name,
            Code = invitation.Code,
            CreatedByUsername = creator.Username,
            CreatedAt = invitation.CreatedAt,
            ExpiresAt = invitation.ExpiresAt,
            IsUsed = invitation.IsUsed,
            IsExpired = Now > invitation.ExpiresAt
        };
    }
    
    private static string GenerateInviteCode()
    {
        // 12 characters from a cryptographic RNG (36^12 is about 4.7 x 10^18): codes are credentials.
        const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        return new string(System.Security.Cryptography.RandomNumberGenerator.GetItems<char>(chars, 12));
    }
}