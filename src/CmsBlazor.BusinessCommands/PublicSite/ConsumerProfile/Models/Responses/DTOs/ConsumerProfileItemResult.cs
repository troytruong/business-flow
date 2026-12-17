using CmsBlazor.Core.Abstracts;

namespace CmsBlazor.BusinessCommands.PublicSite.ConsumerProfile.Models.Responses.DTOs;

public sealed class ConsumerProfileItemResult : BaseItemResult<ConsumerProfileItemResult>
{
    // Id (inherited) is the consumer's internal Guid PK -- ConsumerIdentityEntity.Id.

    // The human-facing business identifier ("ATS-{yyyyMMddHHmmss}-{6-digit sequence}"), distinct
    // from Id -- see ConsumerIdentityEntity.ClientId.
    public string ClientId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}
