using CmsBlazor.BusinessCommands.BackOffice.Partners.Models.Requests;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;

namespace CmsBlazor.BusinessCommands.BackOffice.Partners.QueryExtensions;

public static class PartnerQueryHandlerExtensions
{
    public static IQueryable<PartnerEntity> BuildQueryWithSearchCriteria(
        this IQueryable<PartnerEntity> queryable,
        SearchCriteriaPartnerRequest searchCriteria)
    {
        queryable = queryable.BuildQueryWithBaseSearchCriteria(searchCriteria);

        if (!string.IsNullOrEmpty(searchCriteria.SearchTerm))
        {
            var term = searchCriteria.SearchTerm.ToLower();
            queryable = queryable.Where(p =>
                p.PartnerId.ToLower().Contains(term) ||
                p.Name.ToLower().Contains(term));
        }

        return queryable;
    }
}
