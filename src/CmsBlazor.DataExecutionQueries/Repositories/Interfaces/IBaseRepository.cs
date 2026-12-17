using System.Linq.Expressions;
using CmsBlazor.Core.Interfaces;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
public interface IBaseRepository<TEntity, TDataExecution, TUserIdentity>
where TEntity : class, IEntityIdentifier
where TDataExecution : IDataExecutable<TEntity>
where TUserIdentity : IdentityUser<Guid>
{
    IQueryable<TEntity> Query { get; }

    Task AddAsync(TEntity entity, bool allowChangedTracking = false);
    Task RemoveAsync(TEntity entity, bool allowChangedTracking = false);
    Task RemoveByIdAsync(Guid id, bool allowChangedTracking = false);
    Task ExecuteRemoveAsync(Expression<Func<TEntity, bool>> condition, bool allowChangedTracking = false);
    Task DeleteAsync(TEntity entity, bool allowChangedTracking = false);
    Task DeleteByIdAsync(Guid id, bool allowChangedTracking = false);
    Task ExecuteDeleteAsync(Expression<Func<TEntity, bool>> condition, bool allowChangedTracking = false);
}