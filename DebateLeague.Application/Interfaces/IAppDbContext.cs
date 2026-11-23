using DebateLeague.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DebateLeague.Application.Interfaces;

/// <summary>
/// The Application layer's view of the database (decision D1 in docs/ROADMAP.md).
/// Implemented by DebateDbContext in Infrastructure. Services keep using EF Core LINQ
/// over these sets, but never depend on the concrete context or the database provider.
/// </summary>
public interface IAppDbContext
{
    DbSet<User> Users { get; }
    DbSet<DebateRound> DebateRounds { get; }
    DbSet<Group> Groups { get; }
    DbSet<GroupMember> GroupMembers { get; }
    DbSet<Message> Messages { get; }
    DbSet<Argument> Arguments { get; }
    DbSet<AIResult> AIResults { get; }
    DbSet<Vote> Votes { get; }
    DbSet<TeamMember> TeamMembers { get; }
    DbSet<Team> Teams { get; }
    DbSet<Turn> Turns { get; }
    DbSet<Invitation> Invitations { get; }
    DbSet<IndividualEvaluation> IndividualEvaluations { get; }
    DbSet<RefreshToken> RefreshTokens { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
