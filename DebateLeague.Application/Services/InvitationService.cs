using DebateLeague.Application.Data;
using DebateLeague.Application.DTOs.Invitation;
using DebateLeague.Application.Interfaces;
using DebateLeague.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DebateLeague.Application.Services;

public class InvitationService : IInvitationService
{
    private readonly DebateDbContext _context;
    private readonly IGroupService _groupService;
    private const int EXPIRATION_DAYS = 7;
    private static readonly Random _random = new Random();

    public InvitationService(DebateDbContext context, IGroupService groupService)
    {
        _context = context;
        _groupService = groupService;
    }
    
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
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddDays(EXPIRATION_DAYS)
        };
        
        await _context.Invitations.AddAsync(invitation);
        await _context.SaveChangesAsync();

        return await GetInvitationDtoAsync(invitation);
    }

    public async Task<List<InvitationReadDto>> GetGroupInvitationsAsync(int groupId)
    {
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

    public async Task<bool> AcceptInvitationAsync(string code, string userId)
    {
        var invitation = await _context.Invitations
            .Include(i => i.Group)
            .FirstOrDefaultAsync(i => i.Code == code);
        
        if (invitation == null)
            return false;
        
        if (DateTime.UtcNow > invitation.ExpiresAt)
            return false;
        
        if (invitation.IsUsed)
            return false;
        
        var success = await _groupService.JoinGroupAsync(invitation.GroupId, userId);

        if (!success)
            return false;
        
        invitation.IsUsed = true;
        invitation.UsedAt = DateTime.UtcNow;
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

        // Add directly to group
        return await _groupService.JoinGroupAsync(groupId, user.Id);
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
            IsExpired = DateTime.UtcNow > invitation.ExpiresAt
        };
    }
    
    private string GenerateInviteCode()
    {
        const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        // Use 12 characters instead of 8 to reduce collision risk
        // 36^12 = 4.7 x 10^18 possible combinations
        lock (_random)
        {
            return new string(Enumerable.Repeat(chars, 12)
                .Select(s => s[_random.Next(s.Length)]).ToArray());
        }
    }
}