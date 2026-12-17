using System.Reflection;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Enums;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Enums;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Requests;

// Campaigns, newest first unless asked otherwise. SearchTerm matches the code or name.
public sealed class SearchCriteriaCampaignRequest : BasePaginatedSearchCriteria<CampaignSortByField>
{
    public SearchCriteriaCampaignRequest()
    {
        SortByField = CampaignSortByField.CreatedDate;
        SortDirection = SortDirection.Descending;
    }

    public CampaignStatus? Status { get; set; }

    protected override (CampaignSortByField SortField, PropertyInfo PropertyInfo)[] InitializeSortFieldMapping()
    {
        return
        [
            (CampaignSortByField.Code, GetEntityPropertyInfo<CampaignEntity>(nameof(CampaignEntity.Code))),
            (CampaignSortByField.Name, GetEntityPropertyInfo<CampaignEntity>(nameof(CampaignEntity.Name))),
            (CampaignSortByField.StartsAt, GetEntityPropertyInfo<CampaignEntity>(nameof(CampaignEntity.StartsAt)))
        ];
    }
}
