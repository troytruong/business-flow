namespace CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Responses.DTOs;

// This consumer's CURRENT status for one ConsumerConsentType, embedded in ConsumerItemResult.Consents
// -- see ConsumerConsentEntity. For the full change-over-time log, see the separate
// GET .../{id}/consents/history endpoint (ConsumerConsentHistoryItemResult).
public sealed class ConsumerConsentSummaryItemResult
{
    // "AdminContact" or "PrivacyPolicy".
    public string ConsentType { get; set; } = string.Empty;

    // "OptIn" or "OptOut".
    public string Status { get; set; } = string.Empty;

    // When the consumer actually made this choice -- see ConsumerConsentEntity.InteractionDate.
    public DateTime InteractionDate { get; set; }

    public DateTime LastUpdatedDate { get; set; }
}
