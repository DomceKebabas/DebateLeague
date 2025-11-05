using DebateLeague.Domain.Entities;

namespace DebateApp.Interfaces
{
    public interface ITokenService
    {
        string CreateToken(User user);
    }
}