using System.Reflection;
using CmsBlazor.BusinessCommands.BackOffice.Partners.Models.Enums;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;

namespace CmsBlazor.BusinessCommands.BackOffice.Partners.Models.Requests;

public sealed class SearchCriteriaPartnerRequest : BasePaginatedSearchCriteria<PartnerSortByField>
{
    protected override (PartnerSortByField SortField, PropertyInfo PropertyInfo)[] InitializeSortFieldMapping()
    {
        return
        [
            (PartnerSortByField.PartnerId, GetEntityPropertyInfo<PartnerEntity>(nameof(PartnerEntity.PartnerId))),
            (PartnerSortByField.Name, GetEntityPropertyInfo<PartnerEntity>(nameof(PartnerEntity.Name)))
        ];
    }
}
