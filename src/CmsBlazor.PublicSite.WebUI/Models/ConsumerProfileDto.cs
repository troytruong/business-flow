namespace CmsBlazor.PublicSite.WebUI.Models;

// Mirrors CmsBlazor.BusinessCommands.PublicSite.ConsumerProfile.Models.Responses.DTOs.ConsumerProfileItemResult.
public sealed class ConsumerProfileDto
{
    // The consumer's internal Guid PK -- ConsumerIdentityEntity.Id.
    public Guid Id { get; set; }

    // The human-facing business identifier ("ATS-{yyyyMMddHHmmss}-{6-digit sequence}"), distinct
    // from Id.
    public string ClientId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public DateTime CreatedDate { get; set; }
    public DateTime? ModifiedDate { get; set; }
}

// Body for PUT /api/consumerprofile/v1 — mirrors UpdateConsumerProfileRequest.
public sealed class UpdateConsumerProfileRequestDto
{
    public string FullName { get; set; } = string.Empty;
}
