using DebateLeague.Application.Interfaces;

namespace DebateLeague.Infrastructure.AI;

/// <summary>
/// Prompt text for the OpenAI scorer, moved unchanged from the pre-Phase-2 AIService.
/// Phase 4 hardens these (system prompt, user content delimited as data, structured output).
/// </summary>
public static class EvaluationPrompts
{
    public static string TeamEvaluation(string topic, IReadOnlyList<ScoringArgument> arguments)
    {
        var pro = arguments.Where(a => a.IsPro).ToList();
        var con = arguments.Where(a => !a.IsPro).ToList();

        return $@"You are an expert debate judge. Evaluate this debate on the topic: '{topic}'

        PRO TEAM ARGUMENTS:
        {string.Join("\n\n", pro.Select((a, i) => $"Argument {i + 1} by {a.Username}:\n{a.Content}"))}

        CON TEAM ARGUMENTS:
        {string.Join("\n\n", con.Select((a, i) => $"Argument {i + 1} by {a.Username}:\n{a.Content}"))}

        Evaluate both teams based on:
        - Argument quality and logic
        - Evidence and reasoning
        - Refutation of opposing arguments
        - Overall persuasiveness

        Respond in this EXACT JSON format:
            {{
                ""proScore"": <number 0-1000>,
                ""conScore"": <number 0-1000>,
                ""summary"": ""<detailed explanation of the decision. Up to 100 words. AIM for 50 words. >""
            }}";
    }

    public static string ParticipantEvaluation(string topic, string userId, IReadOnlyList<ScoringArgument> arguments)
    {
        var mine = arguments.Where(a => a.UserId == userId).ToList();
        var others = arguments.Where(a => a.UserId != userId).ToList();
        var userName = mine.First().Username;
        var teamSide = mine.First().IsPro ? "PRO" : "CON";

        return $@"You are an expert debate judge. Evaluate {userName}'s individual performance in this debate on: '{topic}'

        {userName}'s ARGUMENTS ({teamSide} team):
        {string.Join("\n\n", mine.Select((a, i) => $"Argument {i + 1}:\n{a.Content}"))}

        OTHER PARTICIPANTS' ARGUMENTS:
        {string.Join("\n\n", others.Take(10).Select(a => $"{a.Username} ({(a.IsPro ? "PRO" : "CON")}):\n{a.Content}"))}

        Evaluate {userName} on these criteria:
        1. CONTENT (0-400 points, 40% weight): Argument quality, logic, evidence, reasoning
        2. STRUCTURE (0-200 points, 20% weight): Organization, clarity, flow
        3. STYLE (0-200 points, 20% weight): Language, persuasiveness, engagement
        4. TEAMWORK (0-200 points, 20% weight): Support for teammates, effective rebuttals

        Respond in this EXACT JSON format:
        {{
           ""contentScore"": <0-400>,
           ""structureScore"": <0-200>,
         ""styleScore"": <0-200>,
         ""teamworkScore"": <0-200>,
         ""contentFeedback"": ""<specific feedback on content. LIMIT is 20 words.>"",
         ""structureFeedback"": ""<specific feedback on structure. LIMIT is 20 words.>"",
         ""styleFeedback"": ""<specific feedback on style. LIMIT is 20 words.>"",
         ""teamworkFeedback"": ""<specific feedback on teamwork. LIMIT is 20 words.>"",
         ""strengths"": ""<2-3 key strengths, each on new line. LIMIT is 20 words.>"",
          ""improvementAreas"": ""<2-3 areas to improve, each on new line. LIMIT is 20 words.>""
        }}";
    }
}
