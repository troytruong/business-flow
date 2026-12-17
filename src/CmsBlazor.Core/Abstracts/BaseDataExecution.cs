using System.Linq.Expressions;
using CmsBlazor.Core.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Query;

namespace CmsBlazor.Core.Abstracts;

public abstract class BaseDataExecution<TDbContext, TEntity> 
    where TDbContext : DbContext
    where TEntity : class, IEntityIdentifier
{

    protected readonly IBaseIdentityContext _userIdentityContext;

    protected DbSet<TEntity> _entities => _dbContext.Set<TEntity>();

    protected readonly TDbContext _dbContext;

    protected BaseDataExecution(
        IBaseIdentityContext userIdentityContext,
        TDbContext dbContext)
    {
        _userIdentityContext = userIdentityContext;
        _dbContext = dbContext;
    }

    public virtual async Task<EntityEntry<TEntity>> AddAsync(TEntity entity)
    {
        entity.Id = Guid.NewGuid();
        var entry = await _entities.AddAsync(entity);
        return entry;
    }

    public virtual async Task<EntityEntry<TRelated>> AddRelatedAsync<TRelated>(TRelated entity)
        where TRelated : class, IEntityIdentifier
    {
        entity.Id = Guid.NewGuid();
        return await _dbContext.Set<TRelated>().AddAsync(entity);
    }

    // The caller's setters, then the audit stamp.
    public virtual Task<int> ExecuteUpdateAsync(
        Expression<Func<TEntity, bool>> condition,
        Action<UpdateSettersBuilder<TEntity>> setters,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(setters);

        var now = DateTime.UtcNow;
        Guid? currentUserId = _userIdentityContext.CurrentUserId;
        return _entities.Where(condition).ExecuteUpdateAsync(s =>
        {
            setters(s);
            s.SetProperty(e => EF.Property<DateTime?>(e, nameof(IAuditable.ModifiedDate)), now)
             .SetProperty(e => EF.Property<Guid?>(e, nameof(IAuditable.ModifiedBy)), currentUserId);
        }, cancellationToken);
    }

    public virtual async Task<EntityEntry<TEntity>> RemoveAsync(TEntity entity)
    {
        if (entity is ISoftDeletable softDeletable)
        {
            softDeletable.IsDeleted = true;
            softDeletable.DeletedAt = DateTime.UtcNow;
            softDeletable.DeletedBy = _userIdentityContext.CurrentUserId;
            var entry = _entities.Update(entity);
            return entry;
        }
        return null!;
    }

    public virtual async Task ExecuteRemoveAsync(Expression<Func<TEntity, bool>> condition)
    {
        Guid? currentUserId = _userIdentityContext.CurrentUserId;
        await _entities.Where(condition).ExecuteUpdateAsync(setters => setters
            .SetProperty(e => EF.Property<bool>(e, nameof(ISoftDeletable.IsDeleted)), true)
            .SetProperty(e => EF.Property<DateTime?>(e, nameof(ISoftDeletable.DeletedAt)), DateTime.UtcNow)
            .SetProperty(e => EF.Property<Guid?>(e, nameof(ISoftDeletable.DeletedBy)), currentUserId));
    }

    public virtual async Task<EntityEntry<TEntity>> RemoveByIdAsync(Guid id)
    {
        var entity = await _entities.FindAsync(id);
        if (entity != null)
        {
            return await RemoveAsync(entity);
        }
        return null!;
    }

    public virtual async Task<EntityEntry<TEntity>> DeleteAsync(TEntity entity)
    {
        var entry = _entities.Remove(entity);
        return entry;
    }

    public virtual async Task ExecuteDeleteAsync(Expression<Func<TEntity, bool>> condition)
    {
        await _entities.Where(condition).ExecuteDeleteAsync();
    }

    public virtual async Task<EntityEntry<TEntity>> DeleteByIdAsync(Guid id)
    {
        var entity = await _entities.FindAsync(id);
        if (entity != null)
        {
            return await DeleteAsync(entity);
        }
        return null!;
    }
}
