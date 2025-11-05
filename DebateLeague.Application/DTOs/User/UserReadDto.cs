using DebateLeague.Application.DTOs.Group;

namespace DebateLeague.Application.DTOs.User;

public class UserReadDto
{
    public string Id { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public List<GroupReadDto>? Groups { get; set; }
}