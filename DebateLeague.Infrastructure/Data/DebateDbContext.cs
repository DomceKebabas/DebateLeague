using DebateLeague.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DebateLeague.Infrastructure.Data;

public class DebateDbContext : DbContext
{
    public DbSet<User> Users { get; set; }
    public DbSet<DebateRound> DebateRounds { get; set; }

    public DebateDbContext(DbContextOptions<DebateDbContext> options)
        : base(options) { }
}