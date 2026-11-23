namespace DebateLeague.Infrastructure.Options;

/// <summary>
/// OpenAI settings, bound from the "OpenAI" configuration section.
/// ApiKey is a secret: supply it via user-secrets (dev) or the OpenAI__ApiKey env var (prod).
/// It is only required when FeatureFlags:EnableAIEvaluation is true.
/// </summary>
public class OpenAIOptions
{
    public const string SectionName = "OpenAI";

    public string ApiKey { get; set; } = string.Empty;

    public string Model { get; set; } = "gpt-5-nano";
}
