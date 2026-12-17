using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace CmsBlazor.Core.Interfaces;

public interface IDbContext
{
    DbSet<TEntity> Set<TEntity>() where TEntity : class;
    Task CreateChangedTrackingAsync<TEntity>(
        EntityState changeType,
        Expression<Func<TEntity, bool>> condition,
        Guid? changedBy = null,
        CancellationToken cancellationToken = default) where TEntity : class, IEntityIdentifier;
    Task CreateChangedTrackingAsync<TEntity>(
        EntityEntry<TEntity> entry, 
        Guid? changedBy = null,
        CancellationToken cancellationToken = default) where TEntity : class, IEntityIdentifier;
}
