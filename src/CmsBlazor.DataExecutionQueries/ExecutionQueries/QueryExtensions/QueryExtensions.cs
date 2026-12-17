using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Enums;
using CmsBlazor.Core.Interfaces;
using System.Linq.Expressions;
using System.Reflection;

namespace CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;

public static class QueryExtensions
{
    public static IQueryable<TEntity> QueryById<TEntity>(
        this IQueryable<TEntity> query,
        Guid id) where TEntity : IEntityIdentifier
    {
        return query.Where(e => e.Id == id);
    }

    public static IQueryable<TEntity> QueryByPaging<TEntity>(
        this IQueryable<TEntity> query, Expression<Func<TEntity, bool>> condition = null,
        int offset = 0,
        int limit = 25) where TEntity : IEntityIdentifier
    {
        query = condition == null ? query : query.Where(condition);
        return query
            .Skip(offset)
            .Take(limit);
    }

    public static IQueryable<TEntity> BuildQueryWithBaseSearchCriteria<TEntity, TSortField>(this IQueryable<TEntity> queryable, BasePaginatedSearchCriteria<TSortField> searchCriteria)
        where TEntity : IEntityIdentifier
        where TSortField : struct, Enum
    {
        if (searchCriteria.CreatedDateFrom.HasValue)
        {
            queryable = queryable.Where(e => e.CreatedDate >= searchCriteria.CreatedDateFrom.Value);
        }
        if (searchCriteria.CreatedDateTo.HasValue)
        {
            queryable = queryable.Where(e => e.CreatedDate <= searchCriteria.CreatedDateTo.Value);
        }
        if (searchCriteria.ModifiedDateFrom.HasValue)
        {
            queryable = queryable.Where(e => e.ModifiedDate != null && e.ModifiedDate >= searchCriteria.ModifiedDateFrom.Value);
        }
        if (searchCriteria.ModifiedDateTo.HasValue)
        {
            queryable = queryable.Where(e => e.ModifiedDate != null && e.ModifiedDate <= searchCriteria.ModifiedDateTo.Value);
        }
        return queryable;
    }

    public static IQueryable<TEntity> ApplyOrderBy<TEntity>(
        this IQueryable<TEntity> queryable,
        PropertyInfo sortField, 
        SortDirection sortDirection)
        where TEntity : IEntityIdentifier
    {
        if (sortField == null)
        {
            return sortDirection == SortDirection.Ascending
                    ? queryable.OrderBy(p => p.ModifiedDate)
                    : queryable.OrderByDescending(p => p.ModifiedDate);
        }

        var parameter = Expression.Parameter(typeof(TEntity), "e"); // e =>
        var property = Expression.Property(parameter, sortField.Name); // e.Property
        // Box to object (not sortField.PropertyType, which is a same-type no-op for value types
        // like DateTime/int/bool/enums) — Expression.Lambda<Func<TEntity, object>> requires the
        // body to actually convert to object, which value types can't do without boxing.
        var converted = Expression.Convert(property, typeof(object));
        var lambda = Expression.Lambda<Func<TEntity, object>>(converted, parameter); // e => (object)e.Property

        return sortDirection == SortDirection.Ascending
            ? queryable.OrderBy(lambda)
            : queryable.OrderByDescending(lambda);

    }
}
