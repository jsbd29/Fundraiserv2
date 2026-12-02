using Fundraiser.Models;
using Microsoft.EntityFrameworkCore;

namespace Fundraiser.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Campaign> Campaigns => Set<Campaign>();
    public DbSet<Donation> Donations => Set<Donation>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(entity =>
        {
            // Unique indexes are the real guarantee that no two accounts share an
            // email/nickname. The "AnyAsync" check in UserService is only a friendly
            // early exit; two simultaneous requests could both pass it, but only one
            // can pass the database index.
            entity.HasIndex(u => u.Email).IsUnique();

            // Uniqueness is on the NORMALIZED (lowercase) nickname, so "Bob" and "bob"
            // count as the same nickname. The display Nickname has no index.
            entity.HasIndex(u => u.NormalizedNickname).IsUnique();
        });

        modelBuilder.Entity<Campaign>(entity =>
        {
            entity.Property(c => c.GoalAmount).HasPrecision(18, 2);
            entity.Property(c => c.CurrentAmount).HasPrecision(18, 2);

            entity
                .HasOne(c => c.Owner)
                .WithMany(u => u.Campaigns)
                .HasForeignKey(c => c.OwnerId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Donation>(entity =>
        {
            entity.Property(d => d.Amount).HasPrecision(18, 2);

            entity
                .HasOne(d => d.Campaign)
                .WithMany(c => c.Donations)
                .HasForeignKey(d => d.CampaignId)
                .OnDelete(DeleteBehavior.Cascade);

            entity
                .HasOne(d => d.Donor)
                .WithMany(u => u.Donations)
                .HasForeignKey(d => d.DonorId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }
}
