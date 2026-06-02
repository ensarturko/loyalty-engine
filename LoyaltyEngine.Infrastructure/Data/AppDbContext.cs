using LoyaltyEngine.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace LoyaltyEngine.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<LoyaltyPolicy> LoyaltyPolicies => Set<LoyaltyPolicy>();
    public DbSet<LoyaltyPolicyCondition> LoyaltyPolicyConditions => Set<LoyaltyPolicyCondition>();
    public DbSet<LoyaltyPolicyAction> LoyaltyPolicyActions => Set<LoyaltyPolicyAction>();
    public DbSet<LoyaltyPolicyApproval> LoyaltyPolicyApprovals => Set<LoyaltyPolicyApproval>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<LoyaltyPolicy>(e =>
        {
            e.ToTable("LoyaltyPolicies");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");
            e.Property(x => x.Code).IsRequired().HasMaxLength(100);
            e.Property(x => x.StoreId).IsRequired().HasMaxLength(50);
            e.Property(x => x.ExternalCode).HasMaxLength(100);
            e.Property(x => x.StorefrontDescription).HasMaxLength(500);
            e.Property(x => x.CreatedBy).IsRequired().HasMaxLength(100);
            e.Property(x => x.PolicyType).HasConversion<int>();
            e.Property(x => x.Status).HasConversion<int>();
            e.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
            e.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");
            e.HasIndex(x => x.Code).IsUnique();
            e.HasIndex(x => new { x.PolicyType, x.IsActive, x.Status });

            e.HasMany(x => x.Conditions)
                .WithOne(x => x.LoyaltyPolicy)
                .HasForeignKey(x => x.LoyaltyPolicyId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasMany(x => x.Actions)
                .WithOne(x => x.LoyaltyPolicy)
                .HasForeignKey(x => x.LoyaltyPolicyId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasMany(x => x.Approvals)
                .WithOne(x => x.LoyaltyPolicy)
                .HasForeignKey(x => x.LoyaltyPolicyId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<LoyaltyPolicyCondition>(e =>
        {
            e.ToTable("LoyaltyPolicyConditions");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");
            e.Property(x => x.Code).IsRequired().HasMaxLength(100);
            e.Property(x => x.SecondaryCode).HasMaxLength(100);
            e.Property(x => x.Operator).IsRequired().HasMaxLength(20);
            e.Property(x => x.Value).IsRequired().HasMaxLength(1000);
            e.Property(x => x.ConditionType).HasConversion<int>();
        });

        modelBuilder.Entity<LoyaltyPolicyAction>(e =>
        {
            e.ToTable("LoyaltyPolicyActions");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");
            e.Property(x => x.ActionType).HasConversion<int>();
            e.Property(x => x.ApplicablePriceType).HasMaxLength(100);
            e.Property(x => x.Rate).HasPrecision(10, 4);
            e.Property(x => x.PointValueEquivalent).HasPrecision(18, 2);
            e.Property(x => x.MaxValue).HasPrecision(18, 2);
        });

        modelBuilder.Entity<LoyaltyPolicyApproval>(e =>
        {
            e.ToTable("LoyaltyPolicyApprovals");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");
            e.Property(x => x.RequestedBy).IsRequired().HasMaxLength(100);
            e.Property(x => x.FirstApprovalBy).HasMaxLength(100);
            e.Property(x => x.SecondApprovalBy).HasMaxLength(100);
            e.Property(x => x.Notes).HasMaxLength(500);
            e.Property(x => x.Status).HasConversion<int>();
            e.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        });
    }
}
