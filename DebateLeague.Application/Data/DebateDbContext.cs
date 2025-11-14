using DebateLeague.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DebateLeague.Application.Data;

public class DebateDbContext : DbContext
{
    public DbSet<User> Users { get; set; }
    public DbSet<DebateRound> DebateRounds { get; set; }
    public DbSet<Group> Groups { get; set; }
    public DbSet<GroupMember> GroupMembers { get; set; }
    public DbSet<Message> Messages { get; set; }
    public DbSet<Argument> Arguments { get; set; }
    public DbSet<AIResult> AIResults { get; set; }
    public DbSet<Question> Questions { get; set; }
    public DbSet<Vote> Votes { get; set; }
    public DbSet<TeamMember> TeamMembers { get; set; }
    public DbSet<Team> Teams { get; set; }
    public DbSet<Turn> Turns { get; set; }
    public DbSet<Invitation> Invitations { get; set; }
    public DbSet<IndividualEvaluation> IndividualEvaluations { get; set; }

    public DebateDbContext(DbContextOptions<DebateDbContext> options)
        : base(options) { }
}