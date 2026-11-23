using System.ComponentModel.DataAnnotations;

namespace DebateLeague.Application.DTOs.Argument;

public class ArgumentUpdateDto
{
    [Required, StringLength(10000)]
    public string Content { get; set; } = string.Empty;
}