using CmsBlazor.Core.Abstracts;

namespace CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Responses.DTOs;

// One row from either ConsumerAdminContactConsentHistoryEntity or
// ConsumerPrivacyPolicyConsentHistoryEntity -- GetConsumerConsentHistoryQueryHandler merges both
// tables into one chronological list, with ConsentType telling the two apart. Unlike
// ConsumerConsentSummaryItemResult (the current status only), this is the full append-only log:
// every past status change for this consumer stays here even after a later change supersedes it.
public sealed class ConsumerConsentHistoryItemResult : BaseItemResult<ConsumerConsentHistoryItemResult>
{
    // "AdminContact" or "PrivacyPolicy".
    public string ConsentType { get; set; } = string.Empty;

    // "OptIn" or "OptOut".
    public string Status { get; set; } = string.Empty;

    // When the consumer actually made this choice -- see ConsumerConsentHistoryEntityBase.InteractionDate.
    public DateTime InteractionDate { get; set; }

    public DateTime ChangedDate { get; set; }
}
