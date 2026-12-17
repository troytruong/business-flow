using System.Reflection;
using CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Models.Enums;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Models.Requests;

public sealed class SearchCriteriaNDISRegistrationGroupRequest : BasePaginatedSearchCriteria<NDISRegistrationGroupSortByField>
{
    protected override (NDISRegistrationGroupSortByField SortField, PropertyInfo PropertyInfo)[] InitializeSortFieldMapping()
    {
        return
        [
            (NDISRegistrationGroupSortByField.RegistrationGroupNumber, GetEntityPropertyInfo<NDISRegistrationGroupEntity>(nameof(NDISRegistrationGroupEntity.RegistrationGroupNumber))),
            (NDISRegistrationGroupSortByField.RegistrationGroupName, GetEntityPropertyInfo<NDISRegistrationGroupEntity>(nameof(NDISRegistrationGroupEntity.RegistrationGroupName)))
        ];
    }
}
