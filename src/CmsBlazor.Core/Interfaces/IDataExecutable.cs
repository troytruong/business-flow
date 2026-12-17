using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Query;

namespace CmsBlazor.Core.Interfaces;

public interface IDataExecutable<TEntity>
where TEntity : class, IEntityIdentifier
{
    Task<EntityEntry<TEntity>> AddAsync(TEntity entity);

    // Adds a row that belongs to this entity (a child or history row) the same way AddAsync adds the
    // entity itself; the caller saves.
    Task<EntityEntry<TRelated>> AddRelatedAsync<TRelated>(TRelated entity)
        where TRelated : class, IEntityIdentifier;

    // A set-based conditional update, run at once (inside the caller's transaction, if any), with
    // ModifiedDate/ModifiedBy stamped -- ExecuteUpdate skips the unit of work's audit stamping.
    // Returns how many rows it changed: 0 means none matched the condition.
    Task<int> ExecuteUpdateAsync(Expression<Func<TEntity, bool>> condition,
        Action<UpdateSettersBuilder<TEntity>> setters,
        CancellationToken cancellationToken = default);
    Task<EntityEntry<TEntity>> RemoveAsync(TEntity entity);
    Task ExecuteRemoveAsync(Expression<Func<TEntity, bool>> condition);
    Task<EntityEntry<TEntity>> RemoveByIdAsync(Guid id);
    Task<EntityEntry<TEntity>> DeleteAsync(TEntity entity);
    Task ExecuteDeleteAsync(Expression<Func<TEntity, bool>> condition);
    Task<EntityEntry<TEntity>> DeleteByIdAsync(Guid id);
}
