using System.ComponentModel.DataAnnotations;

namespace DebateLeague.Infrastructure.Options;

/// <summary>Evaluation worker settings, bound from the "Evaluation" configuration section.</summary>
public class EvaluationOptions
{
    public const string SectionName = "Evaluation";

    /// <summary>
    /// How often the worker checks for expired debates and queued evaluations when it isn't
    /// woken up earlier by a new submission.
    /// </summary>
    [Range(1, 3600)]
    public int PollIntervalSeconds { get; set; } = 30;
}
