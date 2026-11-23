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

        // Optimistic concurrency (PostgreSQL's xmin system column): two requests changing the same
        // row at once no longer overwrite each other silently; the loser gets a 409.
        foreach (var entity in new[] { typeof(User), typeof(DebateRound), typeof(Team), typeof(TeamMember) })
        {
            modelBuilder.Entity(entity)
                .Property<uint>("xmin")
                .HasColumnType("xid")
                .ValueGeneratedOnAddOrUpdate()
                .IsConcurrencyToken();
        }

        modelBuilder.Entity<User>()
            .HasIndex(u => u.Username)
            .IsUnique();

        // Hot queries: the turn sequence of a debate, a group's chat page, invitation codes,
        // and one argument per player per debate (decision D8).
        modelBuilder.Entity<Turn>()
            .HasIndex(t => new { t.DebateRoundId, t.TurnNumber })
            .IsUnique();
        modelBuilder.Entity<Message>()
            .HasIndex(m => new { m.GroupId, m.SentAt });
        modelBuilder.Entity<Invitation>()
            .HasIndex(i => i.Code)
            .IsUnique();
        modelBuilder.Entity<Argument>()
            .HasIndex(a => new { a.DebateRoundId, a.UserId })
            .IsUnique();

        // Deleting a debate keeps the chat messages written during it (they stay in the group chat).
        modelBuilder.Entity<Message>()
            .HasOne(m => m.DebateRound)
            .WithMany()
            .HasForeignKey(m => m.DebateRoundId)
            .OnDelete(DeleteBehavior.SetNull);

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