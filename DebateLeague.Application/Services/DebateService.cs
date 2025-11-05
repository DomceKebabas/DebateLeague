using DebateLeague.Application.Interfaces;
using DebateLeague.Domain.Entities;

namespace DebateLeague.Application.Services;

public class DebateService : IDebateService
{
    public Task<List<DebateRound>> GetActiveDebatesAsync()
    {
        // Placeholder - will implement with repository later
        return Task.FromResult(new List<DebateRound>());
    }
}