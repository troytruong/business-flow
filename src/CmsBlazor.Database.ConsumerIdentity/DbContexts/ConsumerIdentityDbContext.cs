using System.Linq.Expressions;
using CmsBlazor.Core.Extensions;
using CmsBlazor.Core.Interfaces;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace CmsBlazor.Database.ConsumerIdentity.DbContexts;

public class ConsumerIdentityDbContext :
IdentityDbContext<Entities.ConsumerIdentityEntity, Entities.ConsumerRoleEntity, Guid>,
IDbContext
{
    // Backs GenerateNextConsumerClientIdAsync -- created via raw SQL in the AddConsumerClientId
    // migration (Postgres sequences aren't modeled through EF's fluent API here, since nothing
    // maps a column directly to it; ClientId is a formatted string, not the raw sequence value).
    // Bounded to 6 digits with CYCLE so the formatted ClientId is always exactly 6 digits there,
    // for the lifetime of the app -- see the migration for why that's an acceptable tradeoff.
    private const string ClientIdSequenceName = "consumer.\"ConsumerClientIdSequence\"";

    public ConsumerIdentityDbContext(DbContextOptions<ConsumerIdentityDbContext> options) : base(options)
    {
    }

    public DbSet<ConsumerOtpEntity> ConsumerOtps { get; set; }
    public DbSet<ConsumerConsentEntity> ConsumerConsents { get; set; }
    public DbSet<ConsumerAdminContactConsentHistoryEntity> ConsumerAdminContactConsentHistories { get; set; }
    public DbSet<ConsumerPrivacyPolicyConsentHistoryEntity> ConsumerPrivacyPolicyConsentHistories { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("consumer");

        modelBuilder.Entity<ConsumerIdentityEntity>(entity =>
        {
            entity.Property(e => e.FullName).HasMaxLength(256);
            entity.Property(e => e.ClientId).IsRequired().HasMaxLength(32);
            entity.HasIndex(e => e.ClientId).IsUnique();
            entity.HasMany(e => e.Roles)
                .WithMany(r => r.Users)
                .UsingEntity<IdentityUserRole<Guid>>(
                    j => j
                        .HasOne<ConsumerRoleEntity>()
                        .WithMany()
                        .HasForeignKey(ur => ur.RoleId)
                        .IsRequired()
                        .OnDelete(DeleteBehavior.Cascade),
                    j => j
                        .HasOne<ConsumerIdentityEntity>()
                        .WithMany()
                        .HasForeignKey(ur => ur.UserId)
                        .IsRequired()
                        .OnDelete(DeleteBehavior.Cascade)
                );
        });

        modelBuilder.Entity<ConsumerRoleEntity>(entity =>
        {
            entity.Property(e => e.CreatedDate).IsRequired();
            entity.HasMany(e => e.Users)
                .WithMany(u => u.Roles)
                .UsingEntity<IdentityUserRole<Guid>>(
                    j => j
                        .HasOne<ConsumerIdentityEntity>()
                        .WithMany()
                        .HasForeignKey(ur => ur.UserId)
                        .IsRequired()
                        .OnDelete(DeleteBehavior.Cascade),
                    j => j
                        .HasOne<ConsumerRoleEntity>()
                        .WithMany()
                        .HasForeignKey(ur => ur.RoleId)
                        .IsRequired()
                        .OnDelete(DeleteBehavior.Cascade)
                );
        });

        modelBuilder.Entity<ConsumerOtpEntity>(entity =>
        {
            entity.ToTable("ConsumerOtps");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Email).IsRequired().HasMaxLength(256);
            entity.Property(e => e.CodeHash).IsRequired().HasMaxLength(64);
            entity.HasIndex(e => new { e.Email, e.Purpose });
        });

        modelBuilder.Entity<ConsumerConsentEntity>(entity =>
        {
            entity.ToTable("ConsumerConsents");
            entity.HasKey(e => e.Id);
            // Enforces "at most one CURRENT row per (consumer, type)" -- callers upsert against
            // this, never blind-insert, so a consumer can never end up with two "current" rows for
            // the same consent type.
            entity.HasIndex(e => new { e.ConsumerId, e.ConsentType }).IsUnique();
            entity.HasOne(e => e.Consumer)
                .WithMany(c => c.Consents)
                .HasForeignKey(e => e.ConsumerId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ConsumerAdminContactConsentHistoryEntity>(entity =>
        {
            entity.ToTable("ConsumerAdminContactConsentHistories");
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.ConsumerId);
            entity.HasOne(e => e.Consumer)
                .WithMany()
                .HasForeignKey(e => e.ConsumerId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ConsumerPrivacyPolicyConsentHistoryEntity>(entity =>
        {
            entity.ToTable("ConsumerPrivacyPolicyConsentHistories");
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.ConsumerId);
            entity.HasOne(e => e.Consumer)
                .WithMany()
                .HasForeignKey(e => e.ConsumerId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.AddChangedTracking();

        modelBuilder.ApplyEnumToStringConversions();

        modelBuilder.ApplySoftDeleteFilter();

        base.OnModelCreating(modelBuilder);
    }

    // Generates the next ClientId, e.g. "ATS-20260809153045-000123" -- the timestamp is this
    // call's own UTC time, and the 6-digit part comes from a dedicated Postgres sequence (nextval
    // is atomic and non-transactional in Postgres, so this is safe to call from both consumer
    // creation paths -- CreateConsumerCommandHandler's UoW transaction and
    // PublicSiteAuthController.Register's plain UserManager.CreateAsync -- without any extra
    // locking, and a call inside a transaction that later rolls back does not "waste" or reuse a
    // number). Called once, right before the new ConsumerIdentityEntity is added -- ClientId never
    // changes after that.
    public async Task<string> GenerateNextConsumerClientIdAsync(CancellationToken cancellationToken = default)
    {
        // No quotes around the hole -- SqlQuery sends it as a real bound parameter (@p0), not a
        // text-substituted literal; nextval(regclass) accepts that at runtime same as a literal.
        // Wrapping it in '' here would instead send the literal text "@p0" as the argument (a
        // real bug hit while testing this against Docker): Postgres would look for a sequence
        // named "@p0" and fail with "relation \"@p0\" does not exist". The AS "Value" alias is
        // required too -- SqlQuery<T> for a scalar type wraps this in `SELECT s."Value" FROM (...)
        // AS s`, so without it Postgres fails with "column s.Value does not exist" (also hit while
        // testing this).
        var next = await Database
            .SqlQuery<long>($"SELECT nextval({ClientIdSequenceName}) AS \"Value\"")
            .SingleAsync(cancellationToken);

        return $"ATS-{DateTime.UtcNow:yyyyMMddHHmmss}-{next:D6}";
    }

    public async Task CreateChangedTrackingAsync<TEntity>(
        EntityState changeType,
        Expression<Func<TEntity, bool>> condition,
        Guid? changedBy = null,
        CancellationToken cancellationToken = default) where TEntity : class, IEntityIdentifier
    {
        await this.CreateChangedTrackingAsync<ConsumerIdentityDbContext, TEntity>(changeType, condition, changedBy, cancellationToken);
    }

    public async Task CreateChangedTrackingAsync<TEntity>(
        EntityEntry<TEntity> entry, 
        Guid? changedBy = null,
        CancellationToken cancellationToken = default) where TEntity : class, IEntityIdentifier
    {
        await this.CreateChangedTrackingAsync<ConsumerIdentityDbContext, TEntity>(entry, changedBy, cancellationToken);
    }
}
