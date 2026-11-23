using System.Text.Json;
using DebateLeague.Application.Interfaces;

namespace DebateLeague.Infrastructure.AI;

/// <summary>
/// Parses the model's JSON replies. Strips Markdown code fences and clamps every score to its
/// documented range, so a misbehaving model can't award 5000 points or negative scores.
/// Throws <see cref="FormatException"/> on unparseable output (the scorer decides the fallback).
/// </summary>
public static class EvaluationResponseParser
{
    public static TeamScores ParseTeamScores(string response)
    {
        var root = Parse(response);
        return new TeamScores(
            ProScore: Clamp(GetInt(root, "proScore"), 0, 1000),
            ConScore: Clamp(GetInt(root, "conScore"), 0, 1000),
            Summary: GetString(root, "summary"));
    }

    public static ParticipantScores ParseParticipantScores(string response)
    {
        var root = Parse(response);
        return new ParticipantScores(
            ContentScore: Clamp(GetInt(root, "contentScore"), 0, 400),
            StructureScore: Clamp(GetInt(root, "structureScore"), 0, 200),
            StyleScore: Clamp(GetInt(root, "styleScore"), 0, 200),
            TeamworkScore: Clamp(GetInt(root, "teamworkScore"), 0, 200),
            ContentFeedback: GetString(root, "contentFeedback"),
            StructureFeedback: GetString(root, "structureFeedback"),
            StyleFeedback: GetString(root, "styleFeedback"),
            TeamworkFeedback: GetString(root, "teamworkFeedback"),
            Strengths: GetString(root, "strengths"),
            ImprovementAreas: GetString(root, "improvementAreas"));
    }

    private static JsonElement Parse(string response)
    {
        var json = response.Replace("```json", "").Replace("```", "").Trim();
        try
        {
            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.Clone();
        }
        catch (JsonException ex)
        {
            throw new FormatException("AI response is not valid JSON.", ex);
        }
    }

    private static int GetInt(JsonElement root, string name)
    {
        if (!root.TryGetProperty(name, out var value))
            throw new FormatException($"AI response is missing '{name}'.");
        return value.ValueKind switch
        {
            JsonValueKind.Number when value.TryGetInt32(out var i) => i,
            JsonValueKind.Number => (int)Math.Round(value.GetDouble()),
            JsonValueKind.String when int.TryParse(value.GetString(), out var s) => s,
            _ => throw new FormatException($"AI response field '{name}' is not a number.")
        };
    }

    private static string GetString(JsonElement root, string name) =>
        root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString() ?? string.Empty
            : string.Empty;

    private static int Clamp(int value, int min, int max) => Math.Clamp(value, min, max);
}
