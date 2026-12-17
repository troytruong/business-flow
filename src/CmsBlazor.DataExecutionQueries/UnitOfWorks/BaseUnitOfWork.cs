using CmsBlazor.Core.Interfaces;
using Microsoft.EntityFrameworkCore;
using CmsBlazor.Security.Interfaces;
using Microsoft.AspNetCore.Identity;
using CmsBlazor.Core.Extensions;

namespace CmsBlazor.DataExecutionQueries.UnitOfWorks;
public abstract class BaseUnitOfWork<TDbContext, TUserIdentity>
    where TDbContext : DbContext
    where TUserIdentity : IdentityUser<Guid>
{
    protected readonly TDbContext _dbContext;
    protected readonly IIdentityContext<TUserIdentity> _userIdentityContext;

    protected BaseUnitOfWork(
        TDbContext dbContext,
        IIdentityContext<TUserIdentity> userIdentityContext)
    {
        _dbContext = dbContext;
        _userIdentityContext = userIdentityContext;
    }

    public virtual async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            if (!_dbContext.ChangeTracker.HasChanges())
            {
                return;
            }

            var currentUser = TryGetCurrentUser();
            _dbContext.ChangeTracker.Entries()
                .Where(e => e.Entity is IAuditable
                            && (e.State == EntityState.Added || e.State == EntityState.Modified))
                .ToList()
                .ForEach(entry =>
                {
                    entry.AuditEntity(currentUser);
                });

            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch(Exception ex)
        {
            throw new Exception("An error occurred while saving changes to the database.", ex);
        }
    }

    // IIdentityContext<T>.CurrentUser throws when it can't resolve an acting user (e.g. no
    // HttpContext at all — a Hangfire background job, not a web request). That's a real "no user"
    // state for audit purposes, not an error: AuditEntity already accepts a null user and simply
    // leaves CreatedBy/ModifiedBy null. Only swallow that specific failure mode; anything else
    // resolving the current user should still surface.
    private IdentityUser<Guid> TryGetCurrentUser()
    {
        try
        {
            return _userIdentityContext.CurrentUser;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    protected async Task<T> ExecuteInTransactionAsync<TUnitOfWork,T>(Func<TUnitOfWork, CancellationToken, Task<T>> action, CancellationToken cancellationToken = default) where TUnitOfWork : BaseUnitOfWork<TDbContext, TUserIdentity>
    {
        ArgumentNullException.ThrowIfNull(action);
        if (typeof(TUnitOfWork) != this.GetType())
        {
            throw new InvalidOperationException($"The unit of work type must be {this.GetType().Name}");
        }

        if (typeof(TUnitOfWork).BaseType != typeof(BaseUnitOfWork<TDbContext, TUserIdentity>))
        {
            throw new InvalidOperationException($"The unit of work type must inherit from BaseUnitOfWork<{typeof(TDbContext).Name}, {typeof(TUserIdentity).Name}>");
        }

        using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var result = await action((TUnitOfWork)this, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return result;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }
}