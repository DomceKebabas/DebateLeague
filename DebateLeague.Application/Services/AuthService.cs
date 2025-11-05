using DebateApp.Interfaces;
using DebateLeague.Application.Data;
using DebateLeague.Application.DTOs.User;
using DebateLeague.Application.Interfaces;
using DebateLeague.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace DebateLeague.Application.Services;

public class AuthService : IAuthService
{
        private readonly DebateDbContext _context;
        private readonly ITokenService _tokenService;

        public AuthService(DebateDbContext context, ITokenService tokenService)
        {
            _context = context;
            _tokenService = tokenService;
        }

        public async Task<(UserReadDto? user, string? token)> RegisterAsync(UserCreateDto dto)
        {
            if (await _context.Users.AnyAsync(u => u.Email == dto.Email))
                return (null, null);

            if (await _context.Users.AnyAsync(u => u.Username == dto.Username))
                return (null, null);

            var hashedPassword = HashPassword(dto.Password);

            var user = new User
            {
                Id = Guid.NewGuid().ToString(),
                Email = dto.Email,
                Username = dto.Username,
                PasswordHash = hashedPassword,
                CreatedAt = DateTime.UtcNow
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            var token = _tokenService.CreateToken(user);

            var userReadDto = new UserReadDto
            {
                Id = user.Id,
                Email = user.Email,
                Username = user.Username
            };

            return (userReadDto, token);
        }

        public async Task<(UserReadDto? user, string? token)> LoginAsync(string email, string password)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);

            if (user == null)
                return (null, null);

            if (!VerifyPassword(password, user.PasswordHash))
                return (null, null);

            var token = _tokenService.CreateToken(user);

            var userReadDto = new UserReadDto
            {
                Id = user.Id,
                Email = user.Email,
                Username = user.Username
            };

            return (userReadDto, token);
        }

        public async Task<UserReadDto?> GetCurrentUserAsync(string userId)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null)
                return null;

            return new UserReadDto
            {
                Id = user.Id,
                Email = user.Email,
                Username = user.Username
            };
        }

        public string HashPassword(string password)
        {
            return BCrypt.Net.BCrypt.HashPassword(password);
        }

        public bool VerifyPassword(string password, string hash)
        {
            return BCrypt.Net.BCrypt.Verify(password, hash);
        }
}