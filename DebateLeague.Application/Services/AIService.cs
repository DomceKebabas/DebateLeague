using DebateLeague.Application.Data;
using DebateLeague.Application.DTOs.AIResult;
using DebateLeague.Application.DTOs.Evaluation;
using DebateLeague.Application.Interfaces;
using DebateLeague.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using OpenAI.Chat;

namespace DebateLeague.Application.Services;

public class AIService : IAIService
{
    private readonly DebateDbContext _context;
    private readonly IConfiguration _configuration;
    private readonly ILeaderboardService _leaderboardService;
    private readonly ChatClient? _chatClient;
    private readonly bool _aiEnabled;
    private static readonly Random _random = new Random();
    
    public AIService(
        DebateDbContext context, 
        IConfiguration configuration,
        ILeaderboardService leaderboardService)
    {
        _context = context;
        _configuration = configuration;
        _leaderboardService = leaderboardService;
        
        _aiEnabled = configuration.GetValue<bool>("FeatureFlags:EnableAIEvaluation");
        
        if (_aiEnabled)
        {
            var apiKey = configuration["OpenAI:ApiKey"];
            if (!string.IsNullOrEmpty(apiKey))
            {
                _chatClient = new ChatClient("gpt-4o", apiKey);
            }
        }
    }

    public async Task<AIResultReadDto?> EvaluateDebateAsync(int debateRoundId)
    {
        // CRITICAL FIX: If AI is disabled, create mock evaluation and return early
        if (!_aiEnabled)
        {
            Console.WriteLine($"⚠️ AI evaluation disabled, creating mock evaluation for debate {debateRoundId}");
            
            var mockResult = await CreateMockEvaluationAsync(debateRoundId);
            
            // Evaluate individuals with mock data
            await EvaluateIndividualsAsync(debateRoundId);
            
            // Update leaderboard
            await _leaderboardService.UpdateUserStatsAfterDebateAsync(debateRoundId);
            
            return mockResult;
        }

        // If AI is enabled but client is null, something is wrong
        if (_chatClient == null)
        {
            throw new InvalidOperationException("AI evaluation is enabled but ChatClient is not initialized");
        }
        
        var debate = await _context.DebateRounds
            .Include(d => d.Group)
            .FirstOrDefaultAsync(d => d.Id == debateRoundId);

        if (debate == null)
            return null;

        // Get all arguments
        var arguments = await _context.Arguments
            .Include(a => a.User)
            .Where(a => a.DebateRoundId == debateRoundId)
            .OrderBy(a => a.CreatedAt)
            .ToListAsync();

        if (!arguments.Any())
            return null;

        // Build context for AI
        var proArguments = arguments.Where(a => a.IsPro).ToList();
        var conArguments = arguments.Where(a => !a.IsPro).ToList();

        var prompt = BuildEvaluationPrompt(debate.Topic, proArguments, conArguments);

        // Call OpenAI
        var response = await _chatClient.CompleteChatAsync(prompt);

        // Validate response structure
        if (response?.Value?.Content == null || response.Value.Content.Count == 0)
        {
            throw new InvalidOperationException("OpenAI returned invalid or empty response");
        }

        var content = response.Value.Content[0].Text;

        if (string.IsNullOrWhiteSpace(content))
        {
            throw new InvalidOperationException("OpenAI returned empty content");
        }

        // Parse response (expecting JSON format)
        var evaluation = ParseEvaluationResponse(content);

        // Save to database
        var result = new AIResult
        {
            DebateRoundId = debateRoundId,
            Summary = evaluation.Summary,
            ProScore = evaluation.ProScore,
            ConScore = evaluation.ConScore,
            CreatedAt = DateTime.UtcNow
        };

        _context.AIResults.Add(result);
        await _context.SaveChangesAsync();

        // IMPORTANT: Evaluate individuals FIRST, then update leaderboard
        Console.WriteLine($"Evaluating individuals for debate {debateRoundId}");
        await EvaluateIndividualsAsync(debateRoundId);

        Console.WriteLine($"Updating leaderboard for debate {debateRoundId}");
        await _leaderboardService.UpdateUserStatsAfterDebateAsync(debateRoundId);

        return new AIResultReadDto
        {
            Id = result.Id,
            DebateRoundId = result.DebateRoundId,
            Summary = result.Summary,
            ProScore = result.ProScore,
            ConScore = result.ConScore,
            CreatedAt = result.CreatedAt
        };
    }

    public async Task<List<IndividualEvaluationReadDto>> EvaluateIndividualsAsync(int debateRoundId)
    {
        var debate = await _context.DebateRounds.FindAsync(debateRoundId);
        if (debate == null)
            return new List<IndividualEvaluationReadDto>();

        var arguments = await _context.Arguments
            .Include(a => a.User)
            .Where(a => a.DebateRoundId == debateRoundId && !a.IsAI)
            .ToListAsync();

        var evaluations = new List<IndividualEvaluationReadDto>();

        // Group arguments by user
        var userArguments = arguments.GroupBy(a => a.UserId);

        foreach (var userGroup in userArguments)
        {
            var userId = userGroup.Key;
            var userArgs = userGroup.ToList();

            // CRITICAL FIX: Use mock data if AI is disabled
            (int ContentScore, int StructureScore, int StyleScore, int TeamworkScore,
             string ContentFeedback, string StructureFeedback, string StyleFeedback,
             string TeamworkFeedback, string Strengths, string ImprovementAreas) evalData;

            if (!_aiEnabled || _chatClient == null)
            {
                // Generate mock evaluation data
                evalData = GenerateMockIndividualEvaluation(userId);
            }
            else
            {
                // Use real AI evaluation
                var prompt = BuildIndividualEvaluationPrompt(
                    debate.Topic,
                    userArgs,
                    arguments.Where(a => a.UserId != userId).ToList()
                );

                var response = await _chatClient.CompleteChatAsync(prompt);
                var content = response.Value.Content[0].Text;

                evalData = ParseIndividualEvaluation(content);
            }

            var evaluation = new IndividualEvaluation
            {
                DebateRoundId = debateRoundId,
                UserId = userId,
                ContentScore = evalData.ContentScore,
                StructureScore = evalData.StructureScore,
                StyleScore = evalData.StyleScore,
                TeamworkScore = evalData.TeamworkScore,
                TotalScore = evalData.ContentScore + evalData.StructureScore + 
                            evalData.StyleScore + evalData.TeamworkScore,
                ContentFeedback = evalData.ContentFeedback,
                StructureFeedback = evalData.StructureFeedback,
                StyleFeedback = evalData.StyleFeedback,
                TeamworkFeedback = evalData.TeamworkFeedback,
                Strengths = evalData.Strengths,
                ImprovementAreas = evalData.ImprovementAreas
            };

            _context.IndividualEvaluations.Add(evaluation);
            await _context.SaveChangesAsync();

            var user = await _context.Users.FindAsync(userId);

            evaluations.Add(new IndividualEvaluationReadDto
            {
                Id = evaluation.Id,
                DebateRoundId = evaluation.DebateRoundId,
                UserId = evaluation.UserId,
                Username = user?.Username ?? "Unknown",
                ContentScore = evaluation.ContentScore,
                StructureScore = evaluation.StructureScore,
                StyleScore = evaluation.StyleScore,
                TeamworkScore = evaluation.TeamworkScore,
                TotalScore = evaluation.TotalScore,
                PointsGained = evaluation.TotalScore,
                ContentFeedback = evaluation.ContentFeedback,
                StructureFeedback = evaluation.StructureFeedback,
                StyleFeedback = evaluation.StyleFeedback,
                TeamworkFeedback = evaluation.TeamworkFeedback,
                Strengths = evaluation.Strengths,
                ImprovementAreas = evaluation.ImprovementAreas
            });

            // Update user's total score
            if (user != null)
            {
                user.TotalScore += evaluation.TotalScore;
                await _context.SaveChangesAsync();
            }
        }

        return evaluations;
    }

    public async Task<IndividualEvaluationReadDto?> GetIndividualEvaluationAsync(int debateId, string userId)
    {
        var evaluation = await _context.IndividualEvaluations
            .Include(e => e.User)
            .FirstOrDefaultAsync(e => e.DebateRoundId == debateId && e.UserId == userId);

        if (evaluation == null)
            return null;

        return new IndividualEvaluationReadDto
        {
            Id = evaluation.Id,
            DebateRoundId = evaluation.DebateRoundId,
            UserId = evaluation.UserId,
            Username = evaluation.User.Username,
            ContentScore = evaluation.ContentScore,
            StructureScore = evaluation.StructureScore,
            StyleScore = evaluation.StyleScore,
            TeamworkScore = evaluation.TeamworkScore,
            TotalScore = evaluation.TotalScore,
            PointsGained = evaluation.TotalScore,
            ContentFeedback = evaluation.ContentFeedback,
            StructureFeedback = evaluation.StructureFeedback,
            StyleFeedback = evaluation.StyleFeedback,
            TeamworkFeedback = evaluation.TeamworkFeedback,
            Strengths = evaluation.Strengths,
            ImprovementAreas = evaluation.ImprovementAreas
        };
    }

    // PRIVATE HELPER METHODS

    private string BuildEvaluationPrompt(string topic, List<Argument> proArgs, List<Argument> conArgs)
    {
        var prompt = $@"You are an expert debate judge. Evaluate this debate on the topic: '{topic}'

        PRO TEAM ARGUMENTS:
        {string.Join("\n\n", proArgs.Select((a, i) => $"Argument {i + 1} by {a.User.Username}:\n{a.Content}"))}

        CON TEAM ARGUMENTS:
        {string.Join("\n\n", conArgs.Select((a, i) => $"Argument {i + 1} by {a.User.Username}:\n{a.Content}"))}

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

        return prompt;
    }
    
    private string BuildIndividualEvaluationPrompt(string topic, List<Argument> userArgs, List<Argument> otherArgs)
    {
        var userName = userArgs.First().User.Username;
        var teamSide = userArgs.First().IsPro ? "PRO" : "CON";

        var prompt = $@"You are an expert debate judge. Evaluate {userName}'s individual performance in this debate on: '{topic}'

        {userName}'s ARGUMENTS ({teamSide} team):
        {string.Join("\n\n", userArgs.Select((a, i) => $"Argument {i + 1}:\n{a.Content}"))}

        OTHER PARTICIPANTS' ARGUMENTS:
        {string.Join("\n\n", otherArgs.Take(10).Select((a, i) => $"{a.User.Username} ({(a.IsPro ? "PRO" : "CON")}):\n{a.Content}"))}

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

        return prompt;
    }
    
    private (string Summary, int ProScore, int ConScore) ParseEvaluationResponse(string response)
    {
        try
        {
            // Remove markdown code blocks if present
            response = response.Replace("```json", "").Replace("```", "").Trim();
            
            var json = System.Text.Json.JsonDocument.Parse(response);
            var root = json.RootElement;

            return (
                Summary: root.GetProperty("summary").GetString() ?? "",
                ProScore: root.GetProperty("proScore").GetInt32(),
                ConScore: root.GetProperty("conScore").GetInt32()
            );
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to parse AI response: {ex.Message}");
            return ("Unable to parse evaluation", 500, 500);
        }
    }

    private (
        int ContentScore, 
        int StructureScore, 
        int StyleScore, 
        int TeamworkScore,
        string ContentFeedback,
        string StructureFeedback,
        string StyleFeedback,
        string TeamworkFeedback,
        string Strengths,
        string ImprovementAreas
    ) ParseIndividualEvaluation(string response)
    {
        try
        {
            response = response.Replace("```json", "").Replace("```", "").Trim();
            
            var json = System.Text.Json.JsonDocument.Parse(response);
            var root = json.RootElement;

            return (
                ContentScore: root.GetProperty("contentScore").GetInt32(),
                StructureScore: root.GetProperty("structureScore").GetInt32(),
                StyleScore: root.GetProperty("styleScore").GetInt32(),
                TeamworkScore: root.GetProperty("teamworkScore").GetInt32(),
                ContentFeedback: root.GetProperty("contentFeedback").GetString() ?? "",
                StructureFeedback: root.GetProperty("structureFeedback").GetString() ?? "",
                StyleFeedback: root.GetProperty("styleFeedback").GetString() ?? "",
                TeamworkFeedback: root.GetProperty("teamworkFeedback").GetString() ?? "",
                Strengths: root.GetProperty("strengths").GetString() ?? "",
                ImprovementAreas: root.GetProperty("improvementAreas").GetString() ?? ""
            );
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to parse individual evaluation: {ex.Message}");
            return (200, 100, 100, 100, "", "", "", "", "", "");
        }
    }

    // CRITICAL FIX: Changed to async and save to database
    private async Task<AIResultReadDto> CreateMockEvaluationAsync(int debateRoundId)
    {
        // Save mock result to database
        var result = new AIResult
        {
            DebateRoundId = debateRoundId,
            ProScore = 650,
            ConScore = 550,
            Summary = "Mock evaluation: PRO team presented stronger arguments with better evidence.",
            CreatedAt = DateTime.UtcNow
        };

        _context.AIResults.Add(result);
        await _context.SaveChangesAsync();

        return new AIResultReadDto
        {
            Id = result.Id,
            DebateRoundId = result.DebateRoundId,
            ProScore = result.ProScore,
            ConScore = result.ConScore,
            Summary = result.Summary,
            CreatedAt = result.CreatedAt
        };
    }

    // CRITICAL FIX: Generate mock individual evaluation data
    private (
        int ContentScore, 
        int StructureScore, 
        int StyleScore, 
        int TeamworkScore,
        string ContentFeedback,
        string StructureFeedback,
        string StyleFeedback,
        string TeamworkFeedback,
        string Strengths,
        string ImprovementAreas
    ) GenerateMockIndividualEvaluation(string userId)
    {
        // Use userId hash to generate consistent random scores for the same user
        var seed = userId.GetHashCode();
        var userRandom = new Random(seed);

        return (
            ContentScore: userRandom.Next(250, 400),
            StructureScore: userRandom.Next(120, 200),
            StyleScore: userRandom.Next(120, 200),
            TeamworkScore: userRandom.Next(120, 200),
            ContentFeedback: "Mock feedback: Strong logical arguments with good evidence.",
            StructureFeedback: "Mock feedback: Well-organized and clear presentation.",
            StyleFeedback: "Mock feedback: Engaging and persuasive language.",
            TeamworkFeedback: "Mock feedback: Good support for team members.",
            Strengths: "Strong logic\nClear communication\nGood evidence",
            ImprovementAreas: "Could address counterarguments more\nVary argument structure"
        );
    }
}