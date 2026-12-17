using System.Linq.Expressions;
using CmsBlazor.Core.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using CmsBlazor.Security.Interfaces;

namespace CmsBlazor.DataExecutionQueries.Repositories;
public abstract class BaseRepository<TEntity, TDataExecution, TUserIdentity> 
where TEntity : class, IEntityIdentifier
where TDataExecution : IDataExecutable<TEntity>
where TUserIdentity : IdentityUser<Guid>
{
    protected readonly IDbContext _context;
    protected readonly TDataExecution _dataExecution;
    protected readonly IIdentityContext<TUserIdentity> _userIdentityContext;
    public IQueryable<TEntity> Query { get; }

    protected BaseRepository(
        IServiceProvider serviceProvider,
        IIdentityContext<TUserIdentity> userIdentityContext,
        IDbContext context)
    {
        _context = context;
        _userIdentityContext = userIdentityContext;
        // TDataExecution is always a concrete class (e.g. PageExecution) at this generic level
        _dataExecution = ActivatorUtilities.CreateInstance<TDataExecution>(serviceProvider, _userIdentityContext, context);
        Query = _context.Set<TEntity>();
    }

    public async Task AddAsync(TEntity entity, bool allowChangedTracking = false)
    {
        var entry = await _dataExecution.AddAsync(entity);
        if (allowChangedTracking)
        {
            await _context
                   .CreateChangedTrackingAsync(entry, 
                                               _userIdentityContext.CurrentUserId);
        }
    }

    public async Task RemoveAsync(TEntity entity, bool allowChangedTracking = false)
    {
        var entry = await _dataExecution.RemoveAsync(entity);
        if (allowChangedTracking)
        {
            await _context
                   .CreateChangedTrackingAsync(entry, 
                                               _userIdentityContext.CurrentUserId);
        }
    }

    public async Task RemoveByIdAsync(Guid id, bool allowChangedTracking = false)
    {
        var entry = await _dataExecution.RemoveByIdAsync(id);
        if (entry?.Entity != null)
        {
            await RemoveAsync(entry.Entity, allowChangedTracking);
        }
    }

    public async Task ExecuteRemoveAsync(Expression<Func<TEntity, bool>> condition, bool allowChangedTracking = false)
    {
        await _dataExecution.ExecuteRemoveAsync(condition);
        if (allowChangedTracking)
        {
            ValidateAndThrowIfInvalidCondition(condition);

            await _context.CreateChangedTrackingAsync(EntityState.Modified,
                                                     condition,
                                                     _userIdentityContext.CurrentUserId);
        }
    }

    public async Task DeleteAsync(TEntity entity, bool allowChangedTracking = false)
    {
        var entry = await _dataExecution.DeleteAsync(entity);
        if (allowChangedTracking)
        {
            await _context
                   .CreateChangedTrackingAsync(entry, 
                                               _userIdentityContext.CurrentUserId);
        }
    }

    public async Task DeleteByIdAsync(Guid id, bool allowChangedTracking = false)
    {
        var entry = await _dataExecution.DeleteByIdAsync(id);
        if (entry?.Entity != null)
        {
            await DeleteAsync(entry.Entity, allowChangedTracking);
        }
    }

    public async Task ExecuteDeleteAsync(Expression<Func<TEntity, bool>> condition, bool allowChangedTracking = false)
    {
        if (allowChangedTracking)
        {
            ValidateAndThrowIfInvalidCondition(condition);

            await _context.CreateChangedTrackingAsync(EntityState.Modified,
                                                     condition,
                                                     _userIdentityContext.CurrentUserId);
        }

        await _dataExecution.ExecuteDeleteAsync(condition);
    }

    private void ValidateAndThrowIfInvalidCondition(Expression<Func<TEntity, bool>> condition)
    {
        if (condition == null)
        {
            throw new ArgumentNullException(nameof(condition));
        }
        var parameterType = condition.Parameters[0].Type;
        if (parameterType != typeof(TEntity))
        {
            throw new ArgumentException("Condition parameter type must be TEntity", nameof(condition));
        }

        if (!typeof(IChangedTrackable).IsAssignableFrom(typeof(TEntity)))
        {
            throw new ArgumentException("TEntity must implement IChangedTrackable for change tracking", nameof(TEntity));
        }
    }
}