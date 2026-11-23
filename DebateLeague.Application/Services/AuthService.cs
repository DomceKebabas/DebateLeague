using DebateLeague.Application.DTOs.User;
using DebateLeague.Application.Interfaces;
using DebateLeague.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DebateLeague.Application.Services;

public class AuthService : IAuthService
{
        private readonly IAppDbContext _context;
        private readonly ITokenService _tokenService;
        private readonly IPasswordHasher _passwordHasher;

        public AuthService(IAppDbContext context, ITokenService tokenService, IPasswordHasher passwordHasher)
        {
            _context = context;
            _tokenService = tokenService;
            _passwordHasher = passwordHasher;
        }

        public async Task<(UserReadDto? user, string? token)> RegisterAsync(UserCreateDto dto)
        {
            var email = NormalizeEmail(dto.Email);

            if (await _context.Users.AnyAsync(u => u.Email.ToLower() == email))
                return (null, null);

            if (await _context.Users.AnyAsync(u => u.Username == dto.Username))
                return (null, null);

            var hashedPassword = _passwordHasher.Hash(dto.Password);

            var user = new User
            {
                Id = Guid.NewGuid().ToString(),
                Email = email,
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
            var normalized = NormalizeEmail(email);
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == normalized);

            if (user == null)
                return (null, null);

            if (!_passwordHasher.Verify(password, user.PasswordHash))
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

        // Emails are compared case-insensitively and stored lower-cased from now on.
        private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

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

}