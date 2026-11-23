using DebateLeague.Application.Interfaces;
using DebateLeague.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DebateLeague.Infrastructure.Persistence;

public class DebateDbContext : DbContext, IAppDbContext
{
    public DbSet<User> Users { get; set; }
    public DbSet<DebateRound> DebateRounds { get; set; }
    public DbSet<Group> Groups { get; set; }
    public DbSet<GroupMember> GroupMembers { get; set; }
    public DbSet<Message> Messages { get; set; }
    public DbSet<Argument> Arguments { get; set; }
    public DbSet<AIResult> AIResults { get; set; }
    public DbSet<Vote> Votes { get; set; }
    public DbSet<TeamMember> TeamMembers { get; set; }
    public DbSet<Team> Teams { get; set; }
    public DbSet<Turn> Turns { get; set; }
    public DbSet<Invitation> Invitations { get; set; }
    public DbSet<IndividualEvaluation> IndividualEvaluations { get; set; }
    public DbSet<RefreshToken> RefreshTokens { get; set; }

    public DebateDbContext(DbContextOptions<DebateDbContext> options)
        : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Add unique constraint on User.Email to prevent duplicate registrations
        modelBuilder.Entity<User>()
            .HasIndex(u => u.Email)
            .IsUnique();

        // Refresh tokens are looked up by the hash of the token the client presents
        modelBuilder.Entity<RefreshToken>()
            .HasIndex(t => t.TokenHash)
            .IsUnique();
        modelBuilder.Entity<RefreshToken>()
            .HasIndex(t => t.UserId);

        // Looking up "my pending invitations" by invited user
        modelBuilder.Entity<Invitation>()
            .HasIndex(i => i.InvitedUserId);

        // Add unique constraint on Team (DebateRoundId, IsPro) to prevent duplicate teams
        modelBuilder.Entity<Team>()
            .HasIndex(t => new { t.DebateRoundId, t.IsPro })
            .IsUnique();

        // Add unique constraint on Vote (DebateRoundId, UserId) to prevent duplicate votes
        modelBuilder.Entity<Vote>()
            .HasIndex(v => new { v.DebateRoundId, v.UserId })
            .IsUnique();

        // Add unique constraint on GroupMember (GroupId, UserId) to prevent duplicate memberships
        modelBuilder.Entity<GroupMember>()
            .HasIndex(gm => new { gm.GroupId, gm.UserId })
            .IsUnique();

        // One evaluation result per debate, and one individual evaluation per participant.
        // Backstop for the single-worker pipeline (decision D3): a duplicate can't be stored.
        modelBuilder.Entity<AIResult>()
            .HasIndex(r => r.DebateRoundId)
            .IsUnique();

        modelBuilder.Entity<IndividualEvaluation>()
            .HasIndex(e => new { e.DebateRoundId, e.UserId })
            .IsUnique();
    }
}