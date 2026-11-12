namespace DebateLeague.Tests.IntegrationTests.Infrastructure;

/// <summary>
/// A test that asserts the CORRECT behavior for a bug that is known and not fixed yet.
///
/// Skipped by default so CI stays green. Run them with RUN_KNOWN_BUGS=1 to see that they
/// still fail (proving the test detects the bug). When the bug is fixed, replace
/// [KnownBugFact] with a plain [Fact] so it guards against regressions from then on.
/// </summary>
public sealed class KnownBugFactAttribute : FactAttribute
{
    public KnownBugFactAttribute(string bug, string fixedIn)
    {
        if (Environment.GetEnvironmentVariable("RUN_KNOWN_BUGS") != "1")
            Skip = $"Known bug (fix planned in {fixedIn}): {bug}";
    }
}
