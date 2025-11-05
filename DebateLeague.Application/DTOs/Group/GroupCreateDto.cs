using System.ComponentModel.DataAnnotations;

namespace DebateLeague.Application.DTOs.Group;

public class GroupCreateDto
{
    [Required]
    public string Name { get; set; } = string.Empty;
    public int OwnerId { get; set; }
}