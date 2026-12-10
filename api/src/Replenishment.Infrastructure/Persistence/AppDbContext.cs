using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Replenishment.Domain.Entities;

namespace Replenishment.Infrastructure.Persistence;

/// <summary>
/// The application database. Inherits the ASP.NET Identity tables (users, roles, user roles, ...)
/// from IdentityDbContext and adds the allocation tables.
/// </summary>
public class AppDbContext : IdentityDbContext<IdentityUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<AllocationRun> AllocationRuns => Set<AllocationRun>();

    public DbSet<Gap> Gaps => Set<Gap>();

    public DbSet<AllocationBatch> AllocationBatches => Set<AllocationBatch>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Creates the Identity model (users, roles, ...). Must run before the customisations below.
        base.OnModelCreating(modelBuilder);

        // Identity names its tables "AspNetUsers" etc.; rename them to match the snake_case naming of the rest of the database.
        modelBuilder.Entity<IdentityUser>().ToTable("users");
        modelBuilder.Entity<IdentityRole>().ToTable("roles");
        modelBuilder.Entity<IdentityUserRole<string>>().ToTable("user_roles");
        modelBuilder.Entity<IdentityUserClaim<string>>().ToTable("user_claims");
        modelBuilder.Entity<IdentityUserLogin<string>>().ToTable("user_logins");
        modelBuilder.Entity<IdentityUserToken<string>>().ToTable("user_tokens");
        modelBuilder.Entity<IdentityRoleClaim<string>>().ToTable("role_claims");

        modelBuilder.Entity<AllocationRun>(run =>
        {
            run.Property(r => r.RunCode).HasMaxLength(20);
            run.HasIndex(r => r.RunCode).IsUnique();

            // Run history is sorted newest first (date, then id as a tie-breaker), so index that order.
            run.HasIndex(r => new { r.RunDate, r.Id }).IsDescending();
        });

        modelBuilder.Entity<Gap>(gap =>
        {
            gap.Property(g => g.GapCode).HasMaxLength(20);
            gap.Property(g => g.StoreCode).HasMaxLength(50);
            gap.Property(g => g.Brand).HasMaxLength(100);
            gap.Property(g => g.ProductType).HasMaxLength(100);
            gap.Property(g => g.Shortfall).HasPrecision(10, 2);

            gap.HasIndex(g => new { g.AllocationRunId, g.GapCode }).IsUnique();

            gap.HasOne(g => g.AllocationRun)
                .WithMany(r => r.Gaps)
                .HasForeignKey(g => g.AllocationRunId)
                .OnDelete(DeleteBehavior.Cascade);

            gap.ToTable(t => t.HasCheckConstraint("ck_gaps_shortfall_not_negative", "shortfall >= 0"));
        });

        modelBuilder.Entity<AllocationBatch>(batch =>
        {
            batch.Property(b => b.BatchCode).HasMaxLength(20);

            batch.HasIndex(b => new { b.GapId, b.BatchCode }).IsUnique();

            batch.HasOne(b => b.Gap)
                .WithMany(g => g.Batches)
                .HasForeignKey(b => b.GapId)
                .OnDelete(DeleteBehavior.Cascade);

            batch.ToTable(t => t.HasCheckConstraint("ck_allocation_batches_units_not_negative", "units >= 0"));
        });
    }
}
