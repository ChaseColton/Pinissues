using Microsoft.EntityFrameworkCore;
using Pinissues.Models;
using System.Collections.Generic;

namespace Pinissues.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<MachineIssue> MachineIssues => Set<MachineIssue>();
    public DbSet<PinballMachine> Machines => Set<PinballMachine>();

    public DbSet<HighScore> HighScores => Set<HighScore>();

    public DbSet<TimeOutPlayer> TimeOutPlayers => Set<TimeOutPlayer>();

}
