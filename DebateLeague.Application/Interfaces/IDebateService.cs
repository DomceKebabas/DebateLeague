using DebateLeague.Domain.Entities;

namespace DebateLeague.Application.Interfaces;

public interface IDebateService
{
    Task<List<DebateRound>> GetActiveDebatesAsync();
}