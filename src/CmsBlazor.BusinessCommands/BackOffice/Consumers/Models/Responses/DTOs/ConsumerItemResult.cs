using CmsBlazor.Core.Abstracts;

namespace CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Responses.DTOs;

public sealed class ConsumerItemResult : BaseItemResult<ConsumerItemResult>
{
    public string ClientId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public bool IsDeleted { get; set; }
    public bool MustChangePassword { get; set; }

    // "NDISParticipant", "NDISProvider", or "NDISSupportCoordinator". Empty only for a row whose
    // Roles navigation wasn't loaded by the query that produced it.
    public string Role { get; set; } = string.Empty;

    // This consumer's current status per ConsumerConsentType -- only populated by
    // GetConsumerByIdQueryHandler (the detail view), which is the only caller that includes the
    // Consents navigation; every other producer of this DTO (create/update/reset-password/set-role,
    // and the paginated list) leaves this empty rather than paying for an extra join it doesn't
    // need. For the change-over-time log, see GET .../{id}/consents/history instead.
    public List<ConsumerConsentSummaryItemResult> Consents { get; set; } = [];
}
