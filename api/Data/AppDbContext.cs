using Microsoft.EntityFrameworkCore;
using SmartLogin.Api.Models;

namespace SmartLogin.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    /// <summary>The accounts. One row per address; the unique index is what actually enforces that.</summary>
    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var user = modelBuilder.Entity<User>();
        user.HasKey(u => u.Id);
        user.Property(u => u.Name).HasMaxLength(60).IsRequired();
        user.Property(u => u.Email).HasMaxLength(254).IsRequired();
        user.Property(u => u.PasswordHash).HasMaxLength(200).IsRequired();
        // The database is the authority on one account per address, not the check before the insert:
        // two sign-ups racing on the same email both pass that check.
        user.HasIndex(u => u.Email).IsUnique();
    }
}
