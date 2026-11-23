using DebateLeague.Domain.Entities;

namespace DebateLeague.Application.Interfaces;

public interface ITokenService
{
    string CreateToken(User user);
}
