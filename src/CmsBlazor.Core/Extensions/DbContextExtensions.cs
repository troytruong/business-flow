using CmsBlazor.Core.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace CmsBlazor.Core.Extensions;

public static class DbContextExtensions
{
    public static ModelBuilder ApplySoftDeleteFilter(this ModelBuilder modelBuilder)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(ISoftDeletable).IsAssignableFrom(entityType.ClrType))
            {
                var method = typeof(DbContextExtensions)
                    .GetMethod(nameof(ApplyFilter), System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!
                    .MakeGenericMethod(entityType.ClrType);

                method.Invoke(null, [modelBuilder]);
            }
        }

        return modelBuilder;
    }

    private static void ApplyFilter<TEntity>(ModelBuilder modelBuilder) where TEntity : class, ISoftDeletable
    {
        modelBuilder.Entity<TEntity>().HasQueryFilter(e => !e.IsDeleted);
    }

    // Longest real enum member name in this codebase today is nowhere near this — it's a bound
    // against runaway future names, not a realistic fit-to-content size.
    private const int EnumStringMaxLength = 64;

    // Applies to every entity/property discovered by the model, present or future — no per-entity
    // .HasConversion<string>() call needed. Stores the enum's member NAME (e.g. "Draft", not 0),
    // so the DB column stays meaningful without cross-referencing the C# enum, and reordering enum
    // members no longer silently changes stored values.
    public static ModelBuilder ApplyEnumToStringConversions(this ModelBuilder modelBuilder)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var property in entityType.GetProperties())
            {
                var propertyType = Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType;
                if (!propertyType.IsEnum)
                {
                    continue;
                }

                var converterType = typeof(EnumToStringConverter<>).MakeGenericType(propertyType);
                var converter = (ValueConverter)Activator.CreateInstance(converterType, [null])!;
                property.SetValueConverter(converter);
                property.SetMaxLength(EnumStringMaxLength);
            }
        }

        return modelBuilder;
    }

    public static void AuditEntity(this EntityEntry entry, IdentityUser<Guid> currentUser) 
    {
        var entity = entry.Entity;

        if (entity is not IEntityIdentifier)
        {
            throw new InvalidOperationException($"Entity of type {entity.GetType().Name} does not implement IEntityIdentifier.");
        }

        if (entity is not IAuditable auditableEntity)
        {
            throw new InvalidOperationException($"Entity of type {entity.GetType().Name} does not implement IAuditable.");
        }

        if (entry.State == EntityState.Added)
        {
            var utcNow = DateTime.UtcNow;
            auditableEntity.CreatedDate = utcNow;
            auditableEntity.CreatedBy = currentUser?.Id;
            auditableEntity.ModifiedDate = utcNow;
            auditableEntity.ModifiedBy = currentUser?.Id;
        }
        else if (entry.State == EntityState.Modified)
        {
            auditableEntity.ModifiedDate = DateTime.UtcNow;
            auditableEntity.ModifiedBy = currentUser?.Id;
        }
    }
}
