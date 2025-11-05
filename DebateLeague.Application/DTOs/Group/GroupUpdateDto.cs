using System.ComponentModel.DataAnnotations;

namespace DebateLeague.Application.DTOs.Group;

public class GroupUpdateDto
{
    [Required]
    public string? Name { get; set; }
}