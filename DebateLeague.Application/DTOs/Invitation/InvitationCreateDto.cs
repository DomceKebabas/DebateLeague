using System.ComponentModel.DataAnnotations;

namespace DebateLeague.Application.DTOs.Invitation;

public class InvitationCreateDto
{
    [Range(1, int.MaxValue)]
    public int GroupId { get; set; }
}