using System.ComponentModel.DataAnnotations;

namespace DebateLeague.Application.DTOs.Group;

public class GroupCreateDto
{
    [Required]
    public string Name { get; set; } = string.Empty;
    public string OwnerId { get; set; } = string.Empty;
}