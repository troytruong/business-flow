using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Requests;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.BusinessCommands.BackOffice.Products.QueryExtensions;

// The search criteria of each paginated list in this feature, as IQueryable -> IQueryable: the base
// criteria (date ranges), SearchTerm and the list's own filters. Ordering and paging are the handler's.
public static class CatalogueSearchQueryExtensions
{
    public static IQueryable<CurrencyEntity> BuildQueryWithSearchCriteria(this IQueryable<CurrencyEntity> queryable, SearchCriteriaCurrencyRequest criteria)
    {
        queryable = queryable.BuildQueryWithBaseSearchCriteria(criteria);
        if (!string.IsNullOrWhiteSpace(criteria.SearchTerm))
        {
            var term = criteria.SearchTerm.Trim().ToLower();
            queryable = queryable.Where(x => x.Code.ToLower().Contains(term) || x.Name.ToLower().Contains(term));
        }

        if (criteria.IsActive is { } isActive)
        {
            queryable = queryable.Where(x => x.IsActive == isActive);
        }

        if (criteria.IsInternal is { } isInternal)
        {
            queryable = queryable.Where(x => x.IsInternal == isInternal);
        }

        return queryable;
    }

    public static IQueryable<UnitTypeEntity> BuildQueryWithSearchCriteria(this IQueryable<UnitTypeEntity> queryable, SearchCriteriaUnitTypeRequest criteria)
    {
        queryable = queryable.BuildQueryWithBaseSearchCriteria(criteria);
        if (!string.IsNullOrWhiteSpace(criteria.SearchTerm))
        {
            var term = criteria.SearchTerm.Trim().ToLower();
            queryable = queryable.Where(x => x.Code.ToLower().Contains(term) || x.Name.ToLower().Contains(term));
        }

        if (criteria.IsActive is { } isActive)
        {
            queryable = queryable.Where(x => x.IsActive == isActive);
        }

        return queryable;
    }

    public static IQueryable<ProductTypeEntity> BuildQueryWithSearchCriteria(this IQueryable<ProductTypeEntity> queryable, SearchCriteriaProductTypeRequest criteria)
    {
        queryable = queryable.BuildQueryWithBaseSearchCriteria(criteria);
        if (!string.IsNullOrWhiteSpace(criteria.SearchTerm))
        {
            var term = criteria.SearchTerm.Trim().ToLower();
            queryable = queryable.Where(x => x.Code.ToLower().Contains(term) || x.Name.ToLower().Contains(term));
        }

        if (criteria.IsActive is { } isActive)
        {
            queryable = queryable.Where(x => x.IsActive == isActive);
        }

        if (criteria.UnitTypeId is { } unitTypeId)
        {
            queryable = queryable.Where(x => x.UnitTypeId == unitTypeId);
        }

        return queryable;
    }

    public static IQueryable<AttributeEntity> BuildQueryWithSearchCriteria(this IQueryable<AttributeEntity> queryable, SearchCriteriaAttributeRequest criteria)
    {
        queryable = queryable.BuildQueryWithBaseSearchCriteria(criteria);
        if (!string.IsNullOrWhiteSpace(criteria.SearchTerm))
        {
            var term = criteria.SearchTerm.Trim().ToLower();
            queryable = queryable.Where(x => x.Code.ToLower().Contains(term) || x.Name.ToLower().Contains(term));
        }

        if (criteria.IsActive is { } isActive)
        {
            queryable = queryable.Where(x => x.IsActive == isActive);
        }

        return queryable;
    }

    public static IQueryable<ProductEntity> BuildQueryWithSearchCriteria(this IQueryable<ProductEntity> queryable, SearchCriteriaProductRequest criteria)
    {
        queryable = queryable.BuildQueryWithBaseSearchCriteria(criteria);
        if (!string.IsNullOrWhiteSpace(criteria.SearchTerm))
        {
            var term = criteria.SearchTerm.Trim().ToLower();
            queryable = queryable.Where(x => x.Code.ToLower().Contains(term) || x.Name.ToLower().Contains(term));
        }

        if (criteria.IsActive is { } isActive)
        {
            queryable = queryable.Where(x => x.IsActive == isActive);
        }

        if (criteria.ProductTypeId is { } productTypeId)
        {
            queryable = queryable.Where(x => x.ProductTypeId == productTypeId);
        }

        return queryable;
    }

    public static IQueryable<ProductVariantEntity> BuildQueryWithSearchCriteria(this IQueryable<ProductVariantEntity> queryable, SearchCriteriaVariantRequest criteria)
    {
        queryable = queryable.BuildQueryWithBaseSearchCriteria(criteria);
        if (!string.IsNullOrWhiteSpace(criteria.SearchTerm))
        {
            var term = criteria.SearchTerm.Trim().ToLower();
            queryable = queryable.Where(x => x.Code.ToLower().Contains(term) || x.Name.ToLower().Contains(term));
        }

        if (criteria.IsActive is { } isActive)
        {
            queryable = queryable.Where(x => x.IsActive == isActive);
        }

        return queryable;
    }

    public static IQueryable<VariantPriceEntity> BuildQueryWithSearchCriteria(this IQueryable<VariantPriceEntity> queryable, SearchCriteriaVariantPriceRequest criteria)
    {
        queryable = queryable.BuildQueryWithBaseSearchCriteria(criteria);
        if (!string.IsNullOrWhiteSpace(criteria.SearchTerm))
        {
            var term = criteria.SearchTerm.Trim().ToLower();
            queryable = queryable.Where(x => x.Currency.Code.ToLower().Contains(term));
        }

        if (criteria.CurrencyId is { } currencyId)
        {
            queryable = queryable.Where(x => x.CurrencyId == currencyId);
        }

        if (criteria.IsCurrent is { } isCurrent)
        {
            queryable = queryable.Where(x => (x.EffectiveTo == null) == isCurrent);
        }

        return queryable;
    }
}
