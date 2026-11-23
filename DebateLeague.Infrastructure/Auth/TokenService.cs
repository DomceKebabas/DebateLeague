using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using DebateLeague.Application.Interfaces;
using DebateLeague.Infrastructure.Options;
using DebateLeague.Domain.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace DebateLeague.Infrastructure.Auth;

public class TokenService : ITokenService
{
    private readonly JwtOptions _jwt;
    private readonly SymmetricSecurityKey _key;

    // JwtOptions are validated at startup (ValidateOnStart in Program.cs),
    // so the signing key is guaranteed to be present and long enough here.
    public TokenService(IOptions<JwtOptions> jwtOptions)
    {
        _jwt = jwtOptions.Value;
        _key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.SigningKey));
    }

    public string CreateToken(User user)
    {
        var claims = new List<Claim>
        {
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim(JwtRegisteredClaimNames.GivenName, user.Username),
            new Claim(ClaimTypes.Name, user.Username),
            new Claim(ClaimTypes.NameIdentifier, user.Id)
        };

        var creds = new SigningCredentials(_key, SecurityAlgorithms.HmacSha512Signature);

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddMinutes(_jwt.AccessTokenMinutes),
            SigningCredentials = creds,
            Issuer = _jwt.Issuer,
            Audience = _jwt.Audience
        };

        var tokenHandler = new JwtSecurityTokenHandler();
        var token = tokenHandler.CreateToken(tokenDescriptor);

        return tokenHandler.WriteToken(token);
    }
}