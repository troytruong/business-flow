using System.Linq.Expressions;
using CmsBlazor.Core.Entities;
using CmsBlazor.Core.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Newtonsoft.Json;

namespace CmsBlazor.Core.Extensions;
public static class ChangedTrackingExtensions
{
    public static string SerializeOriginalValues<TEntity>(this EntityEntry<TEntity> entry) where TEntity : class, IEntityIdentifier
    {
        if (entry.State is not (EntityState.Modified or EntityState.Deleted))
            return null;

        var values = entry.Properties.ToDictionary(
            p => p.Metadata.Name,
            p => p.OriginalValue);

        return JsonConvert.SerializeObject(values);
    }

    public static string SerializeChangedValues<TEntity>(this EntityEntry<TEntity> entry) where TEntity : class, IEntityIdentifier
    {
        if (entry.State == EntityState.Added)
        {
            var values = entry.Properties.ToDictionary(
                p => p.Metadata.Name,
                p => p.CurrentValue);
            return JsonConvert.SerializeObject(values);
        }

        if (entry.State == EntityState.Modified)
        {
            var changed = entry.Properties
                .Where(p => !Equals(p.OriginalValue, p.CurrentValue))
                .ToDictionary(p => p.Metadata.Name, p => p.CurrentValue);
            return changed.Count > 0 ? JsonConvert.SerializeObject(changed) : null;
        }

        return null;
    }

    public static void AddChangedTracking(this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ChangedTrackingEntity>(entity =>
        {
            entity.ToTable("ChangedTrackings");
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.EntityId);
            entity.Property(e => e.EntityType).IsRequired().HasMaxLength(256);
            entity.Property(e => e.TableName).IsRequired().HasMaxLength(256);
            // Conversion + max length come from DbContextExtensions.ApplyEnumToStringConversions(),
            // applied to every enum property automatically — don't configure it here too.
            entity.Property(e => e.ChangeType).IsRequired();
        });
    }

    public static async Task CreateChangedTrackingAsync<TDbContext, TEntity>(
        this TDbContext context,
        EntityState changeType,
        Expression<Func<TEntity, bool>> condition,
        Guid? changedBy = null,
        CancellationToken cancellationToken = default) where TDbContext : DbContext where TEntity : class, IEntityIdentifier
    {
        var entityType = context.Model.FindEntityType(typeof(TEntity));
        var tableName = entityType?.GetTableName();
        if (string.IsNullOrEmpty(tableName))
        {
            throw new InvalidOperationException($"Unable to determine table name for entity type {typeof(TEntity).Name}");
        }

        var queryStringWithOnlyIds = context.Set<TEntity>()
            .AsNoTracking()
            .Where(condition)
            .Select(e => e.Id)
            .ToQueryString();

        // Each of the 3 databases has its own copy of this procedure, one per schema (see
        // src/CmsBlazor.Core/Sql/Procedures/ + each Database.*'s AddChangedTrackingProcedure
        // migration) -- schema-qualify the call explicitly rather than relying on the
        // connection's Postgres search_path (which nothing in this codebase sets) to happen to
        // resolve the unqualified name to the right one.
        var schema = entityType.GetSchema();
        var qualifiedProcedureName = string.IsNullOrEmpty(schema)
            ? "create_changed_tracking"
            : "\"" + schema + "\".create_changed_tracking";
        // Built via concatenation, not string interpolation -- qualifiedProcedureName only ever
        // comes from EF's own model metadata (never external input), but ExecuteSqlRawAsync's
        // analyzer (EF1002) can't tell that from an interpolated string literal.
        var sql = "CALL " + qualifiedProcedureName + "({0}, {1}, {2}, {3}, {4})";

        await context.Database.ExecuteSqlRawAsync(
            sql,
            [typeof(TEntity).Name,
            tableName, queryStringWithOnlyIds,
            changeType.ToString(),
            changedBy as object ?? DBNull.Value],
            cancellationToken);
    }

    public static async Task CreateChangedTrackingAsync<TDbContext, TEntity>(
        this TDbContext context,
        EntityEntry<TEntity> entry, 
        Guid? changedBy = null,
        CancellationToken cancellationToken = default) where TDbContext : DbContext where TEntity : class, IEntityIdentifier
    {
        if (entry.State == EntityState.Unchanged)
        {
            return;
        }

        if (entry.Entity is not IChangedTrackable trackable)
        {
            throw new ArgumentException("TEntity must implement IChangedTrackable for change tracking", entry.Entity.GetType().Name);
        }

        var trackingEntity = new ChangedTrackingEntity
        {
            EntityId = entry.Entity.Id,
            EntityType = entry.Entity.GetType().Name,
            TableName = entry.Metadata.GetTableName() ?? entry.Entity.GetType().Name,
            ChangeType = entry.State,
            OriginalValues = entry.SerializeOriginalValues(),
            ChangedValues = entry.SerializeChangedValues(),
            ChangedBy = changedBy
        };
        await context.AddAsync(trackingEntity, cancellationToken);

        trackable.LastChangedTrackingId = trackingEntity.Id;
    }
}