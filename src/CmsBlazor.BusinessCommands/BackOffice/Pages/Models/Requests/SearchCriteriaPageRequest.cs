using System.Reflection;
using CmsBlazor.BusinessCommands.BackOffice.Pages.Models.Enums;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.BusinessCommands.BackOffice.Pages.Models.Requests;
public sealed class SearchCriteriaPageRequest : BasePaginatedSearchCriteria<PageSortByField>
{
    public PageStatus? PageStatus { get; set; }

    protected override (PageSortByField SortField, PropertyInfo PropertyInfo)[] InitializeSortFieldMapping()
    {
        return 
        [
            (PageSortByField.Title, GetEntityPropertyInfo<PageEntity>(nameof(PageEntity.Title)))
        ];
    }
}