using DebateLeague.Application.DTOs.User;
using DebateLeague.Domain.Entities;

namespace DebateLeague.Application.Interfaces;

public interface IAuthService
{
    Task<(UserReadDto? user, string? token)> RegisterAsync(UserCreateDto dto);
    Task<(UserReadDto? user, string? token)> LoginAsync(string email, string password);
    Task<UserReadDto?> GetCurrentUserAsync(string userId);
    string HashPassword(string password);
    bool VerifyPassword(string password, string hash);
}