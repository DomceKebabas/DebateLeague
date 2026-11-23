namespace DebateLeague.Application.Interfaces;

/// <summary>Password hashing port. Implemented with BCrypt in Infrastructure.</summary>
public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string hash);
}
