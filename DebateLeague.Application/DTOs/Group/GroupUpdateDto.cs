using System.ComponentModel.DataAnnotations;

namespace DebateLeague.Application.DTOs.Group;

public class GroupUpdateDto
{
    [Required, StringLength(100)]
    public string? Name { get; set; }
}