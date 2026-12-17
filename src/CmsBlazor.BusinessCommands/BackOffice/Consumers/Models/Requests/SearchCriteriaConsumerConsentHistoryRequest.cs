using System.Reflection;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Enums;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Enums;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.Database.ConsumerIdentity.Enums;

namespace CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Requests;

// A consumer's consent history across every consent type, newest first unless asked otherwise. SearchTerm
// matches the consent type or status.
public sealed class SearchCriteriaConsumerConsentHistoryRequest : BasePaginatedSearchCriteria<ConsumerConsentHistorySortByField>
{
    public SearchCriteriaConsumerConsentHistoryRequest()
    {
        SortByField = ConsumerConsentHistorySortByField.CreatedDate;
        SortDirection = SortDirection.Descending;
    }

    // Only this consent type.
    public ConsumerConsentType? ConsentType { get; set; }

    public ConsumerConsentStatus? Status { get; set; }

    protected override (ConsumerConsentHistorySortByField SortField, PropertyInfo PropertyInfo)[] InitializeSortFieldMapping()
    {
        return
        [
            (ConsumerConsentHistorySortByField.InteractionDate, GetEntityPropertyInfo<ConsumerConsentHistoryEntityBase>(nameof(ConsumerConsentHistoryEntityBase.InteractionDate)))
        ];
    }
}
