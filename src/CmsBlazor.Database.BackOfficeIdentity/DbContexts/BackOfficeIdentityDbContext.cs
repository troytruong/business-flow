using System.Linq.Expressions;
using CmsBlazor.Core.Extensions;
using CmsBlazor.Core.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace CmsBlazor.Database.BackOfficeIdentity.DbContexts;

public class BackOfficeIdentityDbContext : 
IdentityDbContext<Entities.BackOfficeIdentityEntity, BackOfficeRoleEntity, Guid>, IDbContext
{
    public BackOfficeIdentityDbContext(DbContextOptions<BackOfficeIdentityDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("backoffice");

        modelBuilder.Entity<BackOfficeIdentityEntity>(entity =>
        {
            entity.Property(e => e.FullName).HasMaxLength(256);
            entity.HasMany(e => e.Roles)
                .WithMany(r => r.Users)
                .UsingEntity<IdentityUserRole<Guid>>(
                    j => j
                        .HasOne<BackOfficeRoleEntity>()
                        .WithMany()
                        .HasForeignKey(ur => ur.RoleId)
                        .IsRequired()
                        .OnDelete(DeleteBehavior.Cascade),
                    j => j
                        .HasOne<BackOfficeIdentityEntity>()
                        .WithMany()
                        .HasForeignKey(ur => ur.UserId)
                        .IsRequired()
                        .OnDelete(DeleteBehavior.Cascade)
                );
        });

        modelBuilder.Entity<BackOfficeRoleEntity>(entity =>
        {
            entity.Property(e => e.CreatedDate).IsRequired();
            entity.HasMany(e => e.Users)
                .WithMany(u => u.Roles)
                .UsingEntity<IdentityUserRole<Guid>>(
                    j => j
                        .HasOne<BackOfficeIdentityEntity>()
                        .WithMany()
                        .HasForeignKey(ur => ur.UserId)
                        .IsRequired()
                        .OnDelete(DeleteBehavior.Cascade),
                    j => j
                        .HasOne<BackOfficeRoleEntity>()
                        .WithMany()
                        .HasForeignKey(ur => ur.RoleId)
                        .IsRequired()
                        .OnDelete(DeleteBehavior.Cascade)
                );
        });

        modelBuilder.Entity<PartnerEntity>(entity =>
        {
            entity.ToTable("Partners", "backoffice");
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.PartnerId).IsUnique();
            entity.HasIndex(e => e.PartnerSignature).IsUnique();
            entity.Property(e => e.PartnerId).IsRequired().HasMaxLength(128);
            // Base64 RSA-2048 signature is 344 chars.
            entity.Property(e => e.PartnerSignature).IsRequired().HasMaxLength(512);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(256);
            entity.Property(e => e.Scopes).IsRequired().HasMaxLength(1024);
            entity.Property(e => e.PublicKeyPem).IsRequired().HasColumnType("text");
            entity.Property(e => e.EncryptedPrivateKeyPem).IsRequired().HasColumnType("text");
            entity.Property(e => e.SecretHash).IsRequired().HasMaxLength(256);
        });

        modelBuilder.AddChangedTracking();

        modelBuilder.ApplyEnumToStringConversions();

        modelBuilder.ApplySoftDeleteFilter();

        base.OnModelCreating(modelBuilder);
    }

    public async Task CreateChangedTrackingAsync<TEntity>(
        EntityState changeType,
        Expression<Func<TEntity, bool>> condition,
        Guid? changedBy = null,
        CancellationToken cancellationToken = default) where TEntity : class, IEntityIdentifier
    {
        await this.CreateChangedTrackingAsync<BackOfficeIdentityDbContext, TEntity>(changeType, condition, changedBy, cancellationToken);
    }

    public async Task CreateChangedTrackingAsync<TEntity>(
        EntityEntry<TEntity> entry, 
        Guid? changedBy = null,
        CancellationToken cancellationToken = default) where TEntity : class, IEntityIdentifier
    {
        await this.CreateChangedTrackingAsync<BackOfficeIdentityDbContext, TEntity>(entry, changedBy, cancellationToken);
    }
}
