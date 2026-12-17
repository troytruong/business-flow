using System.Reflection;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Enums;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.ConsumerIdentity.Entities;

namespace CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Requests;

public sealed class SearchCriteriaConsumerRequest : BasePaginatedSearchCriteria<ConsumerSortByField>
{
    protected override (ConsumerSortByField SortField, PropertyInfo PropertyInfo)[] InitializeSortFieldMapping()
    {
        return
        [
            (ConsumerSortByField.FullName, GetEntityPropertyInfo<ConsumerIdentityEntity>(nameof(ConsumerIdentityEntity.FullName))),
            (ConsumerSortByField.Email, GetEntityPropertyInfo<ConsumerIdentityEntity>(nameof(ConsumerIdentityEntity.Email)))
        ];
    }
}
