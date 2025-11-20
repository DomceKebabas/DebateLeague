using DebateLeague.Application.Data;
using DebateLeague.Application.DTOs.AIResult;
using DebateLeague.Application.DTOs.Evaluation;
using DebateLeague.Application.Interfaces;
using DebateLeague.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using OpenAI.Chat;

namespace DebateLeague.Application.Services;

public interface IDebateHubContext
{
    Task BroadcastDebateEvaluated(int groupId, int debateId);
}

public class AIService : IAIService
{
    private readonly DebateDbContext _context;
    private readonly IConfiguration _configuration;
    private readonly ILeaderboardService _leaderboardService;
    private readonly IDebateHubContext? _hubContext;
    private readonly ChatClient? _chatClient;
    private readonly bool _aiEnabled;
    private static readonly Random _random = new Random();
    
    public AIService(
        DebateDbContext context, 
        IConfiguration configuration,
        ILeaderboardService leaderboardService,
        IDebateHubContext? hubContext = null)
    {
        _context = context;
        _configuration = configuration;
        _leaderboardService = leaderboardService;
        _hubContext = hubContext;
        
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
        try
        {
            Console.WriteLine($"🤖 [AIService] Starting evaluation for debate {debateRoundId}");

            if (!_aiEnabled)
            {
                Console.WriteLine($"⚠️ AI disabled, using mock evaluation");
                var mockResult = await CreateMockEvaluationAsync(debateRoundId);
                await EvaluateIndividualsAsync(debateRoundId);
                await BroadcastEvaluationComplete(debateRoundId);
                return mockResult;
            }

            if (_chatClient == null)
            {
                Console.WriteLine($"⚠️ ChatClient is null, using mock evaluation");
                var mockResult = await CreateMockEvaluationAsync(debateRoundId);
                await EvaluateIndividualsAsync(debateRoundId);
                await BroadcastEvaluationComplete(debateRoundId);
                return mockResult;
            }
            
            var debate = await _context.DebateRounds
                .Include(d => d.Group)
                .FirstOrDefaultAsync(d => d.Id == debateRoundId);

            if (debate == null)
            {
                Console.WriteLine($"❌ Debate {debateRoundId} not found");
                return null;
            }

            var arguments = await _context.Arguments
                .Include(a => a.User)
                .Where(a => a.DebateRoundId == debateRoundId)
                .OrderBy(a => a.CreatedAt)
                .ToListAsync();

            if (!arguments.Any())
            {
                Console.WriteLine($"⚠️ No arguments, using mock");
                var mockResult = await CreateMockEvaluationAsync(debateRoundId);
                await EvaluateIndividualsAsync(debateRoundId);
                await BroadcastEvaluationComplete(debateRoundId);
                return mockResult;
            }

            var proArguments = arguments.Where(a => a.IsPro).ToList();
            var conArguments = arguments.Where(a => !a.IsPro).ToList();

            var prompt = BuildEvaluationPrompt(debate.Topic, proArguments, conArguments);

            ChatCompletion response;
            try
            {
                var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                response = await _chatClient.CompleteChatAsync(prompt, cancellationToken: cts.Token);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ OpenAI API failed: {ex.Message}");
                var mockResult = await CreateMockEvaluationAsync(debateRoundId);
                await EvaluateIndividualsAsync(debateRoundId);
                await BroadcastEvaluationComplete(debateRoundId);
                return mockResult;
            }

            if (response?.Value?.Content == null || response.Value.Content.Count == 0)
            {
                Console.WriteLine($"❌ Invalid OpenAI response");
                var mockResult = await CreateMockEvaluationAsync(debateRoundId);
                await EvaluateIndividualsAsync(debateRoundId);
                await BroadcastEvaluationComplete(debateRoundId);
                return mockResult;
            }

            var content = response.Value.Content[0].Text;

            if (string.IsNullOrWhiteSpace(content))
            {
                Console.WriteLine($"❌ Empty OpenAI content");
                var mockResult = await CreateMockEvaluationAsync(debateRoundId);
                await EvaluateIndividualsAsync(debateRoundId);
                await BroadcastEvaluationComplete(debateRoundId);
                return mockResult;
            }

            var evaluation = ParseEvaluationResponse(content);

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

            Console.WriteLine($"✅ AI evaluation saved");

            await EvaluateIndividualsAsync(debateRoundId);
            await BroadcastEvaluationComplete(debateRoundId);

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
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Critical error: {ex.Message}");
            
            try
            {
                var mockResult = await CreateMockEvaluationAsync(debateRoundId);
                await EvaluateIndividualsAsync(debateRoundId);
                await BroadcastEvaluationComplete(debateRoundId);
                return mockResult;
            }
            catch (Exception fallbackEx)
            {
                Console.WriteLine($"❌ Fallback failed: {fallbackEx.Message}");
                return null;
            }
        }
    }

    private async Task BroadcastEvaluationComplete(int debateRoundId)
    {
        try
        {
            var debate = await _context.DebateRounds
                .Include(d => d.Group)
                .FirstOrDefaultAsync(d => d.Id == debateRoundId);

            if (debate != null && _hubContext != null)
            {
                await _hubContext.BroadcastDebateEvaluated(debate.GroupId, debateRoundId);
                Console.WriteLine($"📢 Broadcast sent to group {debate.GroupId}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Broadcast failed: {ex.Message}");
        }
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

        var userArguments = arguments.GroupBy(a => a.UserId);

        foreach (var userGroup in userArguments)
        {
            var userId = userGroup.Key;
            var userArgs = userGroup.ToList();

            (int ContentScore, int StructureScore, int StyleScore, int TeamworkScore,
             string ContentFeedback, string StructureFeedback, string StyleFeedback,
             string TeamworkFeedback, string Strengths, string ImprovementAreas) evalData;

            if (!_aiEnabled || _chatClient == null)
            {
                evalData = GenerateMockIndividualEvaluation(userId);
            }
            else
            {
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

    private async Task<AIResultReadDto> CreateMockEvaluationAsync(int debateRoundId)
    {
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