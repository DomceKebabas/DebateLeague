using System.ComponentModel.DataAnnotations;

namespace DebateLeague.Infrastructure.Options;

/// <summary>
/// JWT settings, bound from the "JWT" configuration section.
/// SigningKey is a secret: supply it via user-secrets (dev) or the JWT__SigningKey env var (prod).
/// Never put it in appsettings.json.
/// </summary>
public class JwtOptions
{
    public const string SectionName = "JWT";

    // HS512 is used for signing, so require at least 64 characters (512 bits).
    [Required(ErrorMessage = "JWT:SigningKey is not configured. Set it with 'dotnet user-secrets set \"JWT:SigningKey\" <value>' or the JWT__SigningKey environment variable.")]
    [MinLength(64, ErrorMessage = "JWT:SigningKey must be at least 64 characters long.")]
    public string SigningKey { get; set; } = string.Empty;

    [Required]
    public string Issuer { get; set; } = string.Empty;

    [Required]
    public string Audience { get; set; } = string.Empty;

    /// <summary>Access tokens are short-lived (decision D9); the refresh token renews them.</summary>
    [Range(1, 1440)]
    public int AccessTokenMinutes { get; set; } = 60;
}
